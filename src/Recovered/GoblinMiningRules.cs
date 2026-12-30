using System;

namespace rfmechanics;

public static class GoblinMiningRules
{
    public static bool Exempt(string codePath, bool isClutterClass, string[] prefixes)
    {
        if (isClutterClass)
        {
            return true;
        }
        if (string.IsNullOrEmpty(codePath) || prefixes == null)
        {
            return false;
        }
        foreach (string value in prefixes)
        {
            if (!string.IsNullOrEmpty(value) && codePath.StartsWith(value, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}
