using System;
using System.Collections;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;
using System.Collections.Generic;

namespace rfmechanics;

// Server-only reads of actual provider state. Neither health fraction nor hit counters
// mean bleeding. The Hunter 0.2.58 creates a Bleeding DoT marker alongside its silent
// damage effect; BloodTrail 1.2.5 owns a separate synchronized flag.
internal sealed class OrcBloodSource
{
    internal readonly bool BloodTrail, Hunter;
    private readonly object? hunter;
    private readonly FieldInfo? silentEffects, ticksLeft;
    internal OrcBloodSource(ICoreAPI api)
    {
        BloodTrail = api.ModLoader.IsModEnabled("bloodtrail");
        Hunter = api.ModLoader.IsModEnabled("thehunter");
        if (Hunter)
        {
            hunter = api.ModLoader.GetModSystem("TheHunter.TheHunterModSystem");
            silentEffects = hunter?.GetType().GetField("silentBleedsByEntityId", BindingFlags.NonPublic | BindingFlags.Instance);
            ticksLeft = hunter?.GetType().GetNestedType("SilentBleedEffect", BindingFlags.NonPublic)?.GetField("TicksLeft");
            if (silentEffects == null || ticksLeft == null)
            {
                Hunter = false;
                api.Logger.Warning("[rfmechanics] Hunter bleeding schema unavailable; adapter disabled.");
            }
        }
    }
    internal bool Available
    {
        get
        {
            if (!BloodTrail && !Hunter)
            {
                RFMechanicsConfig? config = RFMechanicsModSystem.Config;
                if (config == null || !config.EnableRend)
                {
                    return OwnFlag;
                }
            }
            return true;
        }
    }

    private static bool OwnFlag => RFMechanicsModSystem.Config?.EnableOrcBloodFrenzy ?? false;
    internal bool IsBleeding(Entity entity)
    {
        if (!entity.Alive)
        {
            return false;
        }
        if (OrcFrenzyRules.BleedCount(OwnFlag && OrcFrenzyRules.OwnBleedActive(entity.WatchedAttributes.GetLong("rf-orc-bleed-until", 0L), OrcState.NowMs), bloodTrail: BloodTrail && entity.GetBehavior("isBleeding")?.GetType().FullName == "BloodTrail.src.Server.EntityBleedingBehavior" && entity.WatchedAttributes.GetBool("isBleeding"), bloodedOrc: OrcState.IsBloodedOrc(entity), hunter: false) > 0)
        {
            return true;
        }
        if (Hunter && silentEffects?.GetValue(hunter) is IDictionary dictionary && dictionary[entity.EntityId] is IList list)
        {
            bool flag = false;
            for (int i = 0; i < Math.Min(list.Count, 32); i++)
            {
                if (ticksLeft?.GetValue(list[i]) is int num && num > 0)
                {
                    flag = true;
                    break;
                }
            }
            List<DamageOverTimeEffect> list2 = entity.GetBehavior<EntityBehaviorHealth>()?.ActiveDoTEffects;
            if (flag && list2 != null)
            {
                foreach (DamageOverTimeEffect item in list2)
                {
                    if (item.EffectType == 2 && item.TicksLeft > 0)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }
}
