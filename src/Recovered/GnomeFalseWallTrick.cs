using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public class GnomeFalseWallTrick : IGnomeTrick
{
    private static readonly BlockFacing[] NeighbourOrder = new BlockFacing[6]
    {
        BlockFacing.DOWN,
        BlockFacing.UP,
        BlockFacing.NORTH,
        BlockFacing.EAST,
        BlockFacing.SOUTH,
        BlockFacing.WEST
    };

    public string Code => "falsewall";

    public string LangKey => "rfmechanics:gnome-trick-falsewall";

    public int CharmCost(RFMechanicsConfig cfg)
    {
        return cfg.GnomeFalseWallCharmCost;
    }

    public bool TryPerform(IServerPlayer player, BlockSelection aim, RFMechanicsConfig cfg)
    {
        IWorldAccessor world = player.Entity.World;
        if (aim?.Face == null)
        {
            return Refuse(player, "no face");
        }
        BlockPos blockPos = aim.Position.AddCopy(aim.Face);
        Block block = FalseWallFor(world, world.BlockAccessor.GetBlock(aim.Position)) ?? NeighbourWall(world, blockPos);
        if (block == null)
        {
            return Refuse(player, "no look");
        }
        if (!world.BlockAccessor.IsValidPos(blockPos))
        {
            return Refuse(player, "invalid position");
        }
        if (!WithinRange(player.Entity, blockPos, player.WorldData.PickingRange + 1f))
        {
            return Refuse(player, "out of range");
        }
        if (world.GetIntersectingEntities(blockPos, block.CollisionBoxes, (Entity e) => e.IsInteractable).Length != 0)
        {
            return Refuse(player, "entity in cell");
        }
        if (world.BlockAccessor.GetBlock(blockPos, 3).Id != 0)
        {
            return Refuse(player, "cell occupied");
        }
        if (!world.Claims.TryAccess(player, blockPos, EnumBlockAccessFlags.BuildOrBreak))
        {
            GnomeCharm.LogRefusal(player, Code, "claim");
            return false;
        }
        if (!GnomeCharm.CanSpend(player, CharmCost(cfg), cfg))
        {
            return Refuse(player, "charm");
        }
        GnomeFalseWallLedger.Prune(player.Entity, world);
        if (cfg.EnableGnomeFalseWallUnloadedKeep)
        {
            while (GnomeFalseWallLedger.Count(player.Entity) >= cfg.GnomeFalseWallMax)
            {
                BlockPos blockPos2 = GnomeFalseWallLedger.OldestLoaded(player.Entity, world);
                if ((object)blockPos2 == null)
                {
                    GnomeCharm.LogRefusal(player, Code, "every wall is in an unloaded chunk");
                    GnomeCharm.PlayDull(player);
                    RaceFeedbackModSystem.Send(player.Entity, "gnome-walls-far");
                    return false;
                }
                BlockFalseWall.Collapse(world, blockPos2);
                GnomeFalseWallLedger.Remove(player.Entity, blockPos2);
            }
        }
        else
        {
            while (GnomeFalseWallLedger.Count(player.Entity) >= cfg.GnomeFalseWallMax)
            {
                BlockPos blockPos3 = GnomeFalseWallLedger.Oldest(player.Entity);
                if ((object)blockPos3 == null)
                {
                    break;
                }
                if (world.BlockAccessor.GetBlock(blockPos3) is BlockFalseWall)
                {
                    BlockFalseWall.Collapse(world, blockPos3);
                }
                GnomeFalseWallLedger.Remove(player.Entity, blockPos3);
            }
        }
        world.BlockAccessor.SetBlock(block.Id, blockPos);
        GnomeFalseWallLedger.Add(player.Entity, blockPos);
        GnomeCharm.TrySpend(player, CharmCost(cfg), cfg);
        return true;
    }

    private bool Refuse(IServerPlayer player, string reason)
    {
        GnomeCharm.LogRefusal(player, Code, reason);
        GnomeCharm.PlayDull(player);
        return false;
    }

    internal static string? LookFor(Block source)
    {
        if (source.Code?.Domain != "game")
        {
            return null;
        }
        string[] array = source.Code.Path.Split('-');
        switch (array[0])
        {
        case "rock":
            if (array.Length == 2)
            {
                return array[1];
            }
            break;
        case "cobblestone":
            if (array.Length == 2)
            {
                return "cobble-" + array[1];
            }
            break;
        case "stonebricks":
            if (array.Length == 2)
            {
                return "brick-stone-" + array[1];
            }
            break;
        case "claybricks":
            if (array.Length == 3 && array[1] == "good" && array[2] == "fire")
            {
                return "brick-fire";
            }
            break;
        case "refractorybricks":
            if (array.Length == 3 && array[1] == "good")
            {
                return "brick-refractory-" + array[2];
            }
            break;
        case "log":
            if (array.Length == 4 && (array[1] == "placed" || array[1] == "grown"))
            {
                return "log-" + array[2];
            }
            break;
        case "planks":
            if (array.Length == 3)
            {
                return "planks-" + array[1];
            }
            break;
        case "soil":
            if (array.Length == 3)
            {
                return "soil-" + array[1];
            }
            break;
        }
        return null;
    }

    private static Block? FalseWallFor(IWorldAccessor world, Block source)
    {
        string text = LookFor(source);
        if (text != null)
        {
            return world.GetBlock(new AssetLocation("rfmechanics", "falsewall-" + text));
        }
        return null;
    }

    private static Block? NeighbourWall(IWorldAccessor world, BlockPos cell)
    {
        Block[] array = new Block[NeighbourOrder.Length];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = FalseWallFor(world, world.BlockAccessor.GetBlock(cell.AddCopy(NeighbourOrder[i])));
        }
        Block result = null;
        int num = 0;
        for (int j = 0; j < array.Length; j++)
        {
            if (array[j] == null)
            {
                continue;
            }
            int num2 = 0;
            for (int k = 0; k < array.Length; k++)
            {
                if (array[k] == array[j])
                {
                    num2++;
                }
            }
            if (num2 > num)
            {
                result = array[j];
                num = num2;
            }
        }
        return result;
    }

    private static bool WithinRange(EntityPlayer entity, BlockPos cell, double range)
    {
        Vec3d vec3d = new Vec3d(entity.Pos.X, entity.Pos.InternalY + entity.LocalEyePos.Y, entity.Pos.Z);
        Vec3d pos = new Vec3d((double)cell.X + 0.5, (double)cell.InternalY + 0.5, (double)cell.Z + 0.5);
        return (double)vec3d.SquareDistanceTo(pos) <= range * range;
    }
}
