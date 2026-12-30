using System;

namespace rfmechanics;

public static class GoblinDodgeRules
{
    public static bool Allowed(bool enabled, string? raceCode, string[]? races)
    {
        if (!enabled)
        {
            return true;
        }
        if (string.IsNullOrEmpty(raceCode) || races == null)
        {
            return false;
        }
        for (int i = 0; i < races.Length; i++)
        {
            if (string.Equals(races[i], raceCode, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
