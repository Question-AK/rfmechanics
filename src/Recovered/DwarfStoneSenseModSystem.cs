using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public class DwarfStoneSenseModSystem : ModSystem
{
    private const int TickMs = 250;

    private ICoreClientAPI? capi;

    private DwarfStonebraceModSystem? stonebrace;

    private long lastHeldMs = -1L;

    internal bool Active { get; private set; }

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.LeaveWorld += Reset;
        api.Event.RegisterGameTickListener(OnTick, 250);
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.LeaveWorld -= Reset;
        }
        capi = null;
        stonebrace = null;
        base.Dispose();
    }

    private void Reset()
    {
        Active = false;
        lastHeldMs = -1L;
    }

    private void OnTick(float dt)
    {
        Active = false;
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (capi == null || config == null || !config.EnableDwarfStoneSense)
        {
            return;
        }
        if (stonebrace == null)
        {
            stonebrace = capi.ModLoader.GetModSystem<DwarfStonebraceModSystem>();
        }
        long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
        DwarfStonebraceModSystem? dwarfStonebraceModSystem = stonebrace;
        if (dwarfStonebraceModSystem != null && dwarfStonebraceModSystem.ClientStanceActive)
        {
            lastHeldMs = elapsedMilliseconds;
        }
        double num = Math.Clamp(double.IsFinite(config.DwarfStoneSenseLingerSeconds) ? config.DwarfStoneSenseLingerSeconds : 8.0, 0.0, 60.0) * 1000.0;
        if (lastHeldMs < 0 || (double)(elapsedMilliseconds - lastHeldMs) > num)
        {
            return;
        }
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        if (entityPlayer == null)
        {
            return;
        }
        PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
        if (behavior != null && behavior.Race == PlayerRace.Dwarf)
        {
            double x = entityPlayer.Pos.X;
            double z = entityPlayer.Pos.Z;
            if (!(entityPlayer.Pos.Y >= (double)capi.World.BlockAccessor.GetRainMapHeightAt((int)Math.Floor(x), (int)Math.Floor(z))))
            {
                Active = true;
            }
        }
    }

    internal static void SpawnSoftFog(ICoreClientAPI capi, Vec3d at, int argb, int count, double size, int glow)
    {
        float num = (float)size;
        capi.World.SpawnParticles(new SimpleParticleProperties
        {
            ParticleModel = EnumParticleModel.Quad,
            Color = ColorUtil.ToRgba((argb >> 24) & 0xFF, (argb >> 16) & 0xFF, (argb >> 8) & 0xFF, argb & 0xFF),
            MinQuantity = Math.Clamp(count, 0, 20),
            AddQuantity = 0f,
            MinPos = new Vec3d(at.X - 0.2, at.Y - 0.2, at.Z - 0.2),
            AddPos = new Vec3d(0.4, 0.4, 0.4),
            MinVelocity = new Vec3f(-0.012f, 0.004f, -0.012f),
            AddVelocity = new Vec3f(0.024f, 0.012f, 0.024f),
            SelfPropelled = true,
            MinSize = num * 0.8f,
            MaxSize = num * 1.2f,
            LifeLength = 1.5f,
            addLifeLength = 1f,
            GravityEffect = 0f,
            WithTerrainCollision = false,
            VertexFlags = Math.Clamp(glow, 0, 255),
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -255f)
        });
    }
}
