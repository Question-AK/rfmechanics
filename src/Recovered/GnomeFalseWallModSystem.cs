using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public class GnomeFalseWallModSystem : ModSystem
{
    private const int RaceCheckIntervalMs = 1000;

    private const int ChunkSize = 32;

    private ICoreClientAPI? capi;

    private List<BlockFalseWall>? walls;

    private bool? lastIsGnome;

    public override void Start(ICoreAPI api)
    {
        api.RegisterBlockClass("BlockFalseWall", typeof(BlockFalseWall));
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        api.ModLoader.GetModSystem<GnomeTrickRegistry>().Register(new GnomeFalseWallTrick());
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        api.ModLoader.GetModSystem<GnomeTrickRegistry>().Register(new GnomeFalseWallTrick());
        capi = api;
        api.Event.RegisterGameTickListener((float _) =>
        {
            CheckLocalRace();
        }, 1000);
    }

    private void CheckLocalRace()
    {
        PlayerRaceBehavior playerRaceBehavior = capi.World.Player?.Entity?.GetBehavior<PlayerRaceBehavior>();
        if (playerRaceBehavior == null)
        {
            return;
        }
        bool flag = playerRaceBehavior.Race == PlayerRace.Gnome;
        if (flag == lastIsGnome)
        {
            return;
        }
        lastIsGnome = flag;
        if (walls == null)
        {
            walls = CollectWalls();
        }
        if (walls.Count == 0)
        {
            return;
        }
        foreach (BlockFalseWall wall in walls)
        {
            wall.SetLocalGnome(flag);
        }
        RetesselateLoadedWalls();
    }

    private List<BlockFalseWall> CollectWalls()
    {
        List<BlockFalseWall> list = new List<BlockFalseWall>();
        foreach (Block block in capi.World.Blocks)
        {
            if (block is BlockFalseWall item)
            {
                list.Add(item);
            }
        }
        return list;
    }

    private void RetesselateLoadedWalls()
    {
        IClientPlayer player = capi.World.Player;
        IBlockAccessor blockAccessor = capi.World.BlockAccessor;
        int num = player.WorldData.LastApprovedViewDistance / 32 + 1;
        int num2 = (int)player.Entity.Pos.X / 32;
        int num3 = (int)player.Entity.Pos.Z / 32;
        int num4 = blockAccessor.MapSizeY / 32;
        for (int i = num2 - num; i <= num2 + num; i++)
        {
            for (int j = num3 - num; j <= num3 + num; j++)
            {
                for (int k = 0; k < num4; k++)
                {
                    IWorldChunk chunk = blockAccessor.GetChunk(i, k, j);
                    if (chunk != null && HoldsWall(chunk))
                    {
                        int num5 = 16;
                        blockAccessor.MarkBlockDirty(new BlockPos(i * 32 + num5, k * 32 + num5, j * 32 + num5, 0));
                    }
                }
            }
        }
    }

    private bool HoldsWall(IWorldChunk chunk)
    {
        chunk.Unpack_ReadOnly();
        IChunkBlocks data = chunk.Data;
        if (data == null)
        {
            return false;
        }
        foreach (BlockFalseWall wall in walls)
        {
            if (data.ContainsBlock(wall.Id))
            {
                return true;
            }
        }
        return false;
    }
}
