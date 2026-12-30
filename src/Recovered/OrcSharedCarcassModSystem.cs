using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class OrcSharedCarcassModSystem : ModSystem
{
    private ICoreServerAPI? sapi;

    private long tick;

    private readonly Dictionary<long, Entity> held = new Dictionary<long, Entity>();

    private readonly List<long> ended = new List<long>();

    internal IEnumerable<Entity> Carcasses => held.Values;

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        tick = api.Event.RegisterGameTickListener(Tick, 1000);
        api.Event.OnEntityLoaded += Track;
        api.Event.OnEntitySpawn += Track;
    }

    internal void Hold(Entity carcass)
    {
        held[carcass.EntityId] = carcass;
    }

    private void Track(Entity entity)
    {
        if (!entity.Alive && OrcSharedCarcass.IsStamped(entity))
        {
            Hold(entity);
        }
    }

    private void Tick(float dt)
    {
        if (held.Count == 0)
        {
            return;
        }
        long nowMs = OrcState.NowMs;
        ended.Clear();
        foreach (KeyValuePair<long, Entity> item in held)
        {
            Entity value = item.Value;
            if (value.Alive || value.State == EnumEntityState.Despawned)
            {
                ended.Add(item.Key);
            }
            else if (OrcCarcassRules.HoldExpired(nowMs, OrcSharedCarcass.HoldUntil(value)))
            {
                value.GetBehavior<EntityBehaviorDeadDecay>()?.DecayNow();
                ended.Add(item.Key);
            }
        }
        foreach (long item2 in ended)
        {
            held.Remove(item2);
        }
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(tick);
            sapi.Event.OnEntityLoaded -= Track;
            sapi.Event.OnEntitySpawn -= Track;
        }
        held.Clear();
        base.Dispose();
    }
}
