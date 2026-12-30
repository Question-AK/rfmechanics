using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public class BlockFalseWall : Block, ITexPositionSource
{
    private static readonly AssetLocation CollapseSound = new AssetLocation("game", "sounds/effect/extinguish");

    private const string GhostPrefix = "ghost-";

    private volatile bool localIsGnome;

    private MeshData? ghostMesh;

    private ICoreClientAPI? capi;

    public TextureAtlasPosition? this[string textureCode]
    {
        get
        {
            CompositeTexture compositeTexture = GhostTexture(textureCode);
            if (capi != null && compositeTexture?.Baked != null)
            {
                return capi.BlockTextureAtlas.Positions[compositeTexture.Baked.TextureSubId];
            }
            return null;
        }
    }

    public Size2i? AtlasSize => capi?.BlockTextureAtlas.Size;

    public override void OnLoaded(ICoreAPI api)
    {
        base.OnLoaded(api);
        capi = api as ICoreClientAPI;
    }

    internal void SetLocalGnome(bool isGnome)
    {
        if (isGnome && ghostMesh == null)
        {
            ghostMesh = BuildGhostMesh();
        }
        localIsGnome = isGnome;
    }

    public override Cuboidf[] GetCollisionBoxes(IBlockAccessor blockAccessor, BlockPos pos)
    {
        if (!localIsGnome)
        {
            return base.GetCollisionBoxes(blockAccessor, pos);
        }
        return Array.Empty<Cuboidf>();
    }

    public override void OnJsonTesselation(ref MeshData sourceMesh, ref int[] lightRgbsByCorner, BlockPos pos, Block[] chunkExtBlocks, int extIndex3d)
    {
        if (localIsGnome && ghostMesh != null)
        {
            sourceMesh = ghostMesh;
        }
        else
        {
            base.OnJsonTesselation(ref sourceMesh, ref lightRgbsByCorner, pos, chunkExtBlocks, extIndex3d);
        }
    }

    public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1f)
    {
        Collapse(world, pos, byPlayer);
        if (world.Side == EnumAppSide.Server)
        {
            EntityPlayer entityPlayer = GnomeFalseWallLedger.RemoveFromAnyOwner(world, pos);
            if (entityPlayer != null)
            {
                BurstOwner(world, pos, entityPlayer, byPlayer);
            }
        }
    }

    private static void BurstOwner(IWorldAccessor world, BlockPos pos, EntityPlayer owner, IPlayer? breaker)
    {
        if (breaker != null && owner.Player is IServerPlayer serverPlayer && !(serverPlayer.PlayerUID == breaker.PlayerUID))
        {
            double num = GnomeBurst.Config(world)?.GnomeBurstWallRange ?? 0.0;
            if ((double)owner.Pos.SquareDistanceTo((double)pos.X + 0.5, (double)pos.InternalY + 0.5, (double)pos.Z + 0.5) <= num * num)
            {
                GnomeBurst.TryStart(serverPlayer);
            }
        }
    }

    internal static void Collapse(IWorldAccessor world, BlockPos pos, IPlayer? byPlayer = null)
    {
        Puff(world, pos, byPlayer);
        world.BlockAccessor.SetBlock(0, pos);
    }

    internal static void Puff(IWorldAccessor world, BlockPos pos, IPlayer? byPlayer = null)
    {
        world.SpawnParticles(CollapseSmoke(pos), byPlayer);
        world.PlaySoundAt(CollapseSound, pos, 0.0, byPlayer, randomizePitch: true, 16f, 0.5f);
    }

    private CompositeTexture? GhostTexture(string textureCode)
    {
        if (!Textures.TryGetValue("ghost-" + textureCode, out var value))
        {
            if (!Textures.TryGetValue("ghost-all", out var value2))
            {
                return null;
            }
            return value2;
        }
        return value;
    }

    private MeshData? BuildGhostMesh()
    {
        if (capi == null || GhostTexture("all") == null)
        {
            return null;
        }
        Shape shape = Vintagestory.API.Common.Shape.TryGet(capi, new AssetLocation("game", "shapes/block/basic/cube.json"));
        if (shape == null)
        {
            return null;
        }
        capi.Tesselator.TesselateShape("falsewall ghost", shape, out var modeldata, this, null, 0, 0, 0);
        for (int i = 0; i < modeldata.RenderPassCount; i++)
        {
            modeldata.RenderPassesAndExtraBits[i] = 3;
        }
        return modeldata;
    }

    private static SimpleParticleProperties CollapseSmoke(BlockPos pos)
    {
        return new SimpleParticleProperties(16f, 24f, ColorUtil.ToRgba(150, 110, 110, 110), new Vec3d(pos.X, pos.InternalY, pos.Z), new Vec3d(pos.X + 1, pos.InternalY + 1, pos.Z + 1), new Vec3f(-1f / 32f, 0.1f, -1f / 32f), new Vec3f(1f / 32f, 0.1f, 1f / 32f), 2f, -1f / 160f, 0.2f, 1f, EnumParticleModel.Quad)
        {
            SizeEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, -0.25f),
            SelfPropelled = true,
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.QUADRATIC, -15f)
        };
    }
}
