using System;

namespace rfmechanics;

public static class DwarfForgeHeatRules
{
    public static double Factor(string className, string[] sources, double factor)
    {
        if (string.IsNullOrEmpty(className) || sources == null)
        {
            return 1.0;
        }
        for (int i = 0; i < sources.Length; i++)
        {
            if (string.Equals(sources[i], className, StringComparison.Ordinal))
            {
                return factor;
            }
        }
        return 1.0;
    }

    public static double Clamp01(double value)
    {
        if (double.IsNaN(value))
        {
            return 1.0;
        }
        if (!(value < 0.0))
        {
            if (!(value > 1.0))
            {
                return value;
            }
            return 1.0;
        }
        return 0.0;
    }
}
