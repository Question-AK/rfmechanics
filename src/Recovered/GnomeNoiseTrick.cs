using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GnomeNoiseTrick : IGnomeTrick
{
    private static readonly AssetLocation Chime = new AssetLocation("game", "sounds/tutorialstepsuccess");

    private const float ChimeVolume = 0.35f;

    public string Code => "noise";

    public string LangKey => "rfmechanics:gnome-trick-noise";

    public int CharmCost(RFMechanicsConfig cfg)
    {
        return cfg.GnomeNoiseCharmCost;
    }

    public bool TryPerform(IServerPlayer player, BlockSelection aim, RFMechanicsConfig cfg)
    {
        EntityPlayer entity = player.Entity;
        IWorldAccessor world = entity.World;
        Vec3d pos = new Vec3d(entity.Pos.X, entity.Pos.InternalY + entity.LocalEyePos.Y, entity.Pos.Z);
        Vec3d vec3d = aim.Position.ToVec3d().Add(aim.HitPosition);
        if (!((double)vec3d.DistanceTo(pos) <= cfg.GnomeNoiseAimRange))
        {
            return Refuse(player, "out of range");
        }
        GnomeNoiseSound gnomeNoiseSound = PickSound(cfg, world);
        if (gnomeNoiseSound == null)
        {
            return Refuse(player, "no noise sounds configured");
        }
        if (!GnomeCharm.CanSpend(player, CharmCost(cfg), cfg))
        {
            return Refuse(player, "charm");
        }
        string domainAndPath = gnomeNoiseSound.Assets[world.Rand.Next(gnomeNoiseSound.Assets.Length)];
        world.PlaySoundAt(new AssetLocation(domainAndPath), vec3d.X, vec3d.Y, vec3d.Z, null, randomizePitch: true, cfg.GnomeNoiseHearRange);
        if (cfg.GnomeChimeEnabled)
        {
            ChimeGnomes(world, vec3d, cfg.GnomeNoiseHearRange, entity);
        }
        if (cfg.GnomeNoiseSparkle)
        {
            world.SpawnParticles(Sparkle(vec3d));
        }
        return GnomeCharm.TrySpend(player, CharmCost(cfg), cfg);
    }

    private bool Refuse(IServerPlayer player, string reason)
    {
        GnomeCharm.LogRefusal(player, Code, reason);
        GnomeCharm.PlayDull(player);
        return false;
    }

    private static GnomeNoiseSound? PickSound(RFMechanicsConfig cfg, IWorldAccessor world)
    {
        List<GnomeNoiseSound> list = cfg.GnomeNoiseSounds.FindAll((GnomeNoiseSound s) => s.Assets.Length != 0);
        if (list.Count != 0)
        {
            return list[world.Rand.Next(list.Count)];
        }
        return null;
    }

    private static SimpleParticleProperties Sparkle(Vec3d point)
    {
        return new SimpleParticleProperties(4f, 8f, ColorUtil.ToRgba(200, 255, 250, 215), point.AddCopy(-0.15, -0.15, -0.15), point.AddCopy(0.15, 0.15, 0.15), new Vec3f(-0.1f, 0.1f, -0.1f), new Vec3f(0.1f, 0.3f, 0.1f), 0.5f, 0f, 0.05f, 0.1f, EnumParticleModel.Quad)
        {
            VertexFlags = 4,
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -255f)
        };
    }

    private static void ChimeGnomes(IWorldAccessor world, Vec3d point, float range, EntityPlayer caster)
    {
        double num = (double)range * (double)range;
        IPlayer[] allOnlinePlayers = world.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            EntityPlayer entity = player.Entity;
            if (entity != null && GnomeTrickModSystem.IsGnome(entity) && (entity == caster || !(entity.Pos.SquareDistanceTo(point) > num)))
            {
                world.PlaySoundFor(Chime, player, randomizePitch: false, range, 0.35f);
            }
        }
    }
}
