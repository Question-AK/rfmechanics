using System.Collections.Generic;

namespace rfmechanics;

internal static class GoblinReveal
{
    private static readonly Dictionary<long, Dictionary<string, long>> revealUntilMsByCreature = new Dictionary<long, Dictionary<string, long>>();

    private static readonly Dictionary<long, Dictionary<string, long>> hitUntilMsByCreature = new Dictionary<long, Dictionary<string, long>>();

    private static int sweepCounter;

    internal static void RecordHit(long creatureEntityId, string goblinUid, long revealUntilMs, long nowMs)
    {
        ByGoblin(revealUntilMsByCreature, creatureEntityId)[goblinUid] = revealUntilMs;
        ByGoblin(hitUntilMsByCreature, creatureEntityId)[goblinUid] = revealUntilMs;
        MaybeSweep(nowMs);
    }

    private static Dictionary<string, long> ByGoblin(Dictionary<long, Dictionary<string, long>> map, long creatureEntityId)
    {
        if (!map.TryGetValue(creatureEntityId, out Dictionary<string, long> value))
        {
            value = (map[creatureEntityId] = new Dictionary<string, long>());
        }
        return value;
    }

    internal static void RecordSight(long creatureEntityId, string goblinUid, long revealUntilMs, long nowMs)
    {
        Dictionary<string, long> dictionary = ByGoblin(revealUntilMsByCreature, creatureEntityId);
        long existingUntilMs = (dictionary.TryGetValue(goblinUid, out var value) ? value : 0);
        dictionary[goblinUid] = GoblinScoutingRules.MergeRevealUntil(existingUntilMs, revealUntilMs);
        MaybeSweep(nowMs);
    }

    private static void MaybeSweep(long nowMs)
    {
        if (++sweepCounter >= 256)
        {
            sweepCounter = 0;
            Sweep(revealUntilMsByCreature, nowMs);
            Sweep(hitUntilMsByCreature, nowMs);
        }
    }

    internal static bool IsRevealed(long creatureEntityId, string goblinUid, long nowMs)
    {
        return IsActive(revealUntilMsByCreature, creatureEntityId, goblinUid, nowMs);
    }

    internal static bool IsHitRevealed(long creatureEntityId, string goblinUid, long nowMs)
    {
        return IsActive(hitUntilMsByCreature, creatureEntityId, goblinUid, nowMs);
    }

    private static bool IsActive(Dictionary<long, Dictionary<string, long>> map, long creatureEntityId, string goblinUid, long nowMs)
    {
        if (!map.TryGetValue(creatureEntityId, out Dictionary<string, long> value))
        {
            return false;
        }
        if (!value.TryGetValue(goblinUid, out var value2))
        {
            return false;
        }
        if (value2 <= nowMs)
        {
            value.Remove(goblinUid);
            return false;
        }
        return true;
    }

    internal static void ClearAll()
    {
        revealUntilMsByCreature.Clear();
        hitUntilMsByCreature.Clear();
    }

    private static void Sweep(Dictionary<long, Dictionary<string, long>> map, long nowMs)
    {
        List<long> list = null;
        foreach (KeyValuePair<long, Dictionary<string, long>> item in map)
        {
            List<string> list2 = null;
            foreach (KeyValuePair<string, long> item2 in item.Value)
            {
                if (item2.Value <= nowMs)
                {
                    if (list2 == null)
                    {
                        list2 = new List<string>();
                    }
                    list2.Add(item2.Key);
                }
            }
            if (list2 != null)
            {
                foreach (string item3 in list2)
                {
                    item.Value.Remove(item3);
                }
            }
            if (item.Value.Count == 0)
            {
                if (list == null)
                {
                    list = new List<long>();
                }
                list.Add(item.Key);
            }
        }
        if (list == null)
        {
            return;
        }
        foreach (long item4 in list)
        {
            map.Remove(item4);
        }
    }
}
