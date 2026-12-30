using System;
using System.Collections.Generic;

namespace rfmechanics;

public static class RaceStartLevelsRules
{
    public static int Resolve(int current, int configured)
    {
        if (configured <= current)
        {
            return current;
        }
        return configured;
    }

    public static int? StartLevelFor(IEnumerable<RaceStartLevelRow> rows, string race, string domainCode)
    {
        if (rows == null || race == null || domainCode == null)
        {
            return null;
        }
        int? result = null;
        foreach (RaceStartLevelRow row in rows)
        {
            if (row != null && string.Equals(row.Race, race, StringComparison.OrdinalIgnoreCase) && string.Equals(row.Domain, domainCode, StringComparison.OrdinalIgnoreCase) && (!result.HasValue || row.Level > result.Value))
            {
                result = row.Level;
            }
        }
        return result;
    }

    public static int ResetLevel(int current, int oldRaceStart, int presentRaceStart, int classStart)
    {
        int num = Math.Max(presentRaceStart, classStart);
        if (oldRaceStart <= num || current != oldRaceStart)
        {
            return current;
        }
        return num;
    }
}
