using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class GoblinSkitterModSystem : ModSystem
{
    private sealed class State
    {
        public EntityPlayer Self;

        public EntityBehaviorHealth Health;

        public GoblinSkitterState Cooldown = new GoblinSkitterState();

        public GoblinSkitterModSystem Owner;

        public float OnDamaged(float damage, DamageSource source)
        {
            Owner.Hurt(this, damage, source);
            return damage;
        }
    }

    private const string BonusName = "skitter";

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
            State value;
            if (!config.EnableGoblinSkitter || !GoblinScoutingPatch.IsGoblin(entity, config))
            {
                if (states.ContainsKey(serverPlayer.PlayerUID))
                {
                    Detach(serverPlayer);
                }
            }
            else if (!states.TryGetValue(serverPlayer.PlayerUID, out value) || value.Self != entity)
            {
                Detach(serverPlayer);
                EntityBehaviorHealth behavior = entity.GetBehavior<EntityBehaviorHealth>();
                if (behavior != null)
                {
                    State state = new State
                    {
                        Self = entity,
                        Health = behavior,
                        Owner = this
                    };
                    behavior.onDamaged += state.OnDamaged;
                    states[serverPlayer.PlayerUID] = state;
                }
            }
        }
    }

    private void Hurt(State state, float damage, DamageSource source)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi != null && config != null && config.EnableGoblinSkitter && !(damage <= 0f) && source.Type != EnumDamageType.Heal)
        {
            Entity causeEntity = source.GetCauseEntity();
            if (GoblinSkitterRules.ShouldStart(config.GoblinSkitterAttackersOnly, causeEntity is EntityAgent, causeEntity == state.Self, (int)source.Source, (int)source.Type) && state.Cooldown.TryBurst((double)sapi.World.ElapsedMilliseconds / 1000.0, config.GoblinSkitterCooldownSeconds))
            {
                GoblinTimedSpeed.Set(state.Self, "skitter", config.GoblinSkitterSpeedBonus, config.GoblinSkitterSeconds);
            }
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
