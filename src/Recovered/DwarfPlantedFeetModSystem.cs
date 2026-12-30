using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class DwarfPlantedFeetModSystem : ModSystem
{
    private sealed class State
    {
        public EntityPlayer Self;

        public EntityBehaviorHealth Health;

        public long LastMs = -4611686018427387904L;

        public DwarfPlantedFeetModSystem Owner;

        public float OnDamaged(float damage, DamageSource source)
        {
            Owner.Thud(this, source);
            return damage;
        }
    }

    private const int TickMs = 500;

    private ICoreServerAPI? sapi;

    private long tickId;

    private readonly Dictionary<string, State> states = new Dictionary<string, State>();

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.PlayerDisconnect += Detach;
        tickId = api.Event.RegisterGameTickListener(Tick, 500);
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (!(allOnlinePlayers[i] is IServerPlayer { Entity: { } entity } serverPlayer))
            {
                continue;
            }
            if (config.EnableDwarfPlantedFeet && RaceFeedbackModSystem.HasBehaviorState(entity))
            {
                PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
                if (behavior != null && behavior.Race == PlayerRace.Dwarf)
                {
                    if (!states.TryGetValue(serverPlayer.PlayerUID, out State value) || value.Self != entity)
                    {
                        Detach(serverPlayer);
                        EntityBehaviorHealth behavior2 = entity.GetBehavior<EntityBehaviorHealth>();
                        if (behavior2 != null)
                        {
                            State state = new State
                            {
                                Self = entity,
                                Health = behavior2,
                                Owner = this
                            };
                            behavior2.onDamaged += state.OnDamaged;
                            states[serverPlayer.PlayerUID] = state;
                        }
                    }
                    continue;
                }
            }
            if (states.ContainsKey(serverPlayer.PlayerUID))
            {
                Detach(serverPlayer);
            }
        }
    }

    private void Thud(State state, DamageSource source)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null || source.Type == EnumDamageType.Heal || source.KnockbackStrength <= 0f || source.TicksPerDuration >= 2 || source.GetSourcePosition() == null)
        {
            return;
        }
        EntityPlayer self = state.Self;
        if (self.Properties.KnockbackResistance < 1f)
        {
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        if (elapsedMilliseconds - state.LastMs >= (long)(Math.Clamp(config.DwarfPlantedFeetCooldownSeconds, 0.0, 30.0) * 1000.0))
        {
            state.LastMs = elapsedMilliseconds;
            double x = self.Pos.X;
            double y = self.Pos.Y;
            double z = self.Pos.Z;
            if (!string.IsNullOrWhiteSpace(config.DwarfPlantedFeetSound))
            {
                sapi.World.PlaySoundAt(new AssetLocation(config.DwarfPlantedFeetSound), x, y, z, null, randomizePitch: true, (float)Math.Clamp(config.DwarfPlantedFeetRange, 1.0, 64.0), (float)Math.Clamp(config.DwarfPlantedFeetVolume, 0.0, 2.0));
            }
            sapi.World.SpawnParticles(new SimpleParticleProperties
            {
                ParticleModel = EnumParticleModel.Quad,
                Color = ColorUtil.ToRgba(170, 150, 145, 140),
                MinQuantity = 5f,
                AddQuantity = 3f,
                MinPos = new Vec3d(x - 0.3, y + 0.05, z - 0.3),
                AddPos = new Vec3d(0.6, 0.1, 0.6),
                MinVelocity = new Vec3f(-0.35f, 0.1f, -0.35f),
                AddVelocity = new Vec3f(0.7f, 0.25f, 0.7f),
                MinSize = 0.15f,
                MaxSize = 0.3f,
                LifeLength = 0.5f,
                addLifeLength = 0.3f,
                GravityEffect = 0f,
                OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -255f),
                SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.8f)
            });
        }
    }

    private void Detach(IServerPlayer player)
    {
        if (states.Remove(player.PlayerUID, out State value))
        {
            value.Health.onDamaged -= value.OnDamaged;
        }
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(tickId);
            sapi.Event.PlayerDisconnect -= Detach;
            foreach (State value in states.Values)
            {
                value.Health.onDamaged -= value.OnDamaged;
            }
        }
        states.Clear();
        base.Dispose();
    }
}
