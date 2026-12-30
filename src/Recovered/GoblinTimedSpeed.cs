using System.Runtime.CompilerServices;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

public static class GoblinTimedSpeed
{
    internal const string Source = "rfmechanics-goblin-timed";

    private static readonly ConditionalWeakTable<Entity, GoblinTimedSpeedState> states = new ConditionalWeakTable<Entity, GoblinTimedSpeedState>();

    public static void Set(Entity entity, string name, double value, double seconds)
    {
        if (entity.World.Side != EnumAppSide.Server)
        {
            return;
        }
        if (!states.TryGetValue(entity, out GoblinTimedSpeedState state))
        {
            if (!(value > 0.0) || !(seconds > 0.0))
            {
                return;
            }
            state = states.GetOrCreateValue(entity);
        }
        state.Set(name, value, Now(entity), seconds);
        Apply(entity, state);
        if (value > 0.0 && seconds > 0.0)
        {
            entity.World.RegisterCallback((float _) =>
            {
                Apply(entity, state);
            }, (int)(seconds * 1000.0) + 50);
        }
    }

    private static void Apply(Entity entity, GoblinTimedSpeedState state)
    {
        double threshold = RFMechanicsModSystem.Config?.GoblinTunnelStatWriteThreshold ?? 0.02;
        if (state.NextWrite(Now(entity), threshold, out var value))
        {
            if (value == 0.0)
            {
                entity.Stats.Remove("walkspeed", "rfmechanics-goblin-timed");
            }
            else
            {
                entity.Stats.Set("walkspeed", "rfmechanics-goblin-timed", (float)value);
            }
        }
    }

    private static double Now(Entity entity)
    {
        return (double)entity.World.ElapsedMilliseconds / 1000.0;
    }
}
