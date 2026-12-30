using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class OrcRoar : ModSystem
{
    internal const string Channel = "rfmechanics:orc-roar-v1";

    private ICoreServerAPI? sapi;

    private readonly Dictionary<string, long> lastSoundAt = new Dictionary<string, long>();

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:orc-roar-v1").RegisterMessageType<OrcRoarRequest>().RegisterMessageType<OrcRoarFar>();
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Network.GetChannel("rfmechanics:orc-roar-v1").SetMessageHandler<OrcRoarRequest>(OnRequest);
    }

    public static double FrenzyRangeFor(EntityPlayer player)
    {
        RFMechanicsConfig rFMechanicsConfig = RFMechanicsModSystem.Config ?? new RFMechanicsConfig();
        return OrcRoarRules.FrenzyRange(StepOf(player), rFMechanicsConfig.OrcRoarFrenzyRange, rFMechanicsConfig.OrcBiggestRoarFrenzyRange);
    }

    public static void PlayFarToAllOrcs(ICoreServerAPI sapi, Vec3d pos, int step)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null)
        {
            return;
        }
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (allOnlinePlayers[i] is IServerPlayer { Entity: not null } serverPlayer)
            {
                bool isOrc = RaceTraits.HasTrait(serverPlayer, config.OrcTraitCode);
                double distance = serverPlayer.Entity.Pos.XYZ.DistanceTo(pos);
                if (OrcRoarRules.Listener(isOrc, distance, config.OrcRoarNearRange, config.OrcRoarFarRange) == 2)
                {
                    SendFar(sapi, serverPlayer, pos, step);
                }
            }
        }
    }

    internal static void SendFar(ICoreServerAPI sapi, IServerPlayer listener, Vec3d pos, int step)
    {
        sapi.Network.GetChannel("rfmechanics:orc-roar-v1").SendPacket(new OrcRoarFar
        {
            X = pos.X,
            Y = pos.Y,
            Z = pos.Z,
            Step = step
        }, listener);
    }

    internal static int StepOf(Entity entity)
    {
        return OrcVoiceRules.Step(entity.WatchedAttributes.GetInt("rf-orc-band"), entity.WatchedAttributes.GetBool("rf-orc-biggest"));
    }

    internal void ClearCooldowns(IServerPlayer player)
    {
        lastSoundAt.Remove(player.PlayerUID);
        player.Entity?.WatchedAttributes.SetLong("rf-orc-roar-frenzy-at", 0L);
    }

    internal void CooldownsReadyIn(IServerPlayer player, double seconds)
    {
        RFMechanicsConfig rFMechanicsConfig = RFMechanicsModSystem.Config ?? new RFMechanicsConfig();
        long nowMs = OrcState.NowMs;
        long num = (long)(seconds * 1000.0);
        lastSoundAt[player.PlayerUID] = nowMs - OrcRoarRules.CooldownMs(rFMechanicsConfig.OrcRoarSoundCooldownSeconds) + num;
        player.Entity?.WatchedAttributes.SetLong("rf-orc-roar-frenzy-at", nowMs - OrcRoarRules.CooldownMs(rFMechanicsConfig.OrcRoarFrenzyCooldownMinutes * 60.0) + num);
    }

    private void OnRequest(IServerPlayer player, OrcRoarRequest request)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entity = player.Entity;
        if (sapi != null && config != null && config.EnableOrcRoar && entity != null && entity.Alive && RaceTraits.HasTrait(player, config.OrcTraitCode))
        {
            long nowMs = OrcState.NowMs;
            if (!lastSoundAt.TryGetValue(player.PlayerUID, out var value) || OrcRoarRules.Ready(value, nowMs, OrcRoarRules.CooldownMs(config.OrcRoarSoundCooldownSeconds)))
            {
                lastSoundAt[player.PlayerUID] = nowMs;
                int step = StepOf(entity);
                Vec3d vec3d = entity.Pos.XYZ.Add(0.0, entity.LocalEyePos.Y, 0.0);
                OrcSoundPlayback.Play(sapi, OrcRoarLayers.For(config.OrcRoarVersion), vec3d, (float)OrcVoiceRules.StepPitch(config.OrcRoarPitchByStep, step), 1f, (float)config.OrcRoarNearRange);
                PlayFarToAllOrcs(sapi, vec3d, step);
                ScarePrey(entity, config);
                TryFrenzy(entity, config, nowMs);
            }
        }
    }

    private void ScarePrey(EntityPlayer orc, RFMechanicsConfig cfg)
    {
        float range = (float)cfg.OrcRoarFleeRange;
        if (range > 0f)
        {
            Vec3d from = orc.Pos.XYZ;
            Entity[] entitiesAround = sapi.World.GetEntitiesAround(from, range, range, (Entity e) => e is EntityAgent && !(e is EntityPlayer) && e.Alive && e.Pos.XYZ.SquareDistanceTo(from) <= range * range && OrcRendRules.BodyVolume(e.CollisionBox.XSize, e.CollisionBox.YSize) < cfg.OrcRoarFleeMaxVolume);
            for (int num = 0; num < entitiesAround.Length; num++)
            {
                OrcFlee.Scare((EntityAgent)entitiesAround[num], orc, (float)cfg.OrcRoarFleeSeconds);
            }
        }
    }

    private void TryFrenzy(EntityPlayer orc, RFMechanicsConfig cfg, long now)
    {
        if (!cfg.EnableOrcBloodFrenzy || !cfg.EnableFrenzy)
        {
            return;
        }
        long cooldownMs = OrcRoarRules.CooldownMs(cfg.OrcRoarFrenzyCooldownMinutes * 60.0);
        if (!OrcRoarRules.Ready(orc.WatchedAttributes.GetLong("rf-orc-roar-frenzy-at", 0L), now, cooldownMs))
        {
            return;
        }
        orc.WatchedAttributes.SetLong("rf-orc-roar-frenzy-at", now);
        double num = FrenzyRangeFor(orc);
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            EntityPlayer entity = player.Entity;
            if (entity != null && RaceTraits.HasTrait(player, cfg.OrcTraitCode) && (entity == orc || (double)entity.Pos.XYZ.SquareDistanceTo(orc.Pos.XYZ) <= num * num))
            {
                FrenzyBehavior.Trigger(entity, cfg, now);
            }
        }
        EntityBehaviorHunger behavior = orc.GetBehavior<EntityBehaviorHunger>();
        if (behavior != null)
        {
            behavior.Saturation = (float)OrcFrenzyRules.SaturationAfter(behavior.Saturation, cfg.OrcRoarSatietyCost);
        }
    }

    public override void Dispose()
    {
        lastSoundAt.Clear();
        sapi = null;
    }
}
