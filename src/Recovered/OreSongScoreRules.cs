using System;

namespace rfmechanics;

public static class OreSongScoreRules
{
    public static double Score(int count, int band, double weight, double bandPenalty)
    {
        return weight * (1.0 + (double)Math.Min(count, 32) / 32.0) / (1.0 + (double)band * bandPenalty);
    }

    public static bool Sings(double weight)
    {
        return weight > 0.0;
    }

    public static double WeightFor(string material, string[] keys, double[] values)
    {
        if (keys == null || values == null)
        {
            return 1.0;
        }
        int num = Math.Min(keys.Length, values.Length);
        for (int i = 0; i < num; i++)
        {
            if (string.Equals(keys[i], material, StringComparison.Ordinal))
            {
                return values[i];
            }
        }
        return 1.0;
    }

    public static string ResolveMaterial(string type)
    {
        int num = type.IndexOf('_');
        string text = ((num < 0) ? type : type.Substring(num + 1));
        if (text == "peridot")
        {
            return "olivine";
        }
        return text;
    }
}
