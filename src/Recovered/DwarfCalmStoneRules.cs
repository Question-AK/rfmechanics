using System;
using System.Collections.Generic;

namespace rfmechanics;

public static class DwarfCalmStoneRules
{
    public static bool Allowed(string blockCode, IReadOnlyList<string> prefixes)
    {
        if (string.IsNullOrEmpty(blockCode) || prefixes == null)
        {
            return false;
        }
        for (int i = 0; i < prefixes.Count; i++)
        {
            string value = prefixes[i];
            if (!string.IsNullOrEmpty(value) && blockCode.StartsWith(value, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    public static bool HoldComplete(double heldSeconds, double required)
    {
        return heldSeconds >= required;
    }
}
