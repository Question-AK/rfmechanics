using System;
using System.Collections.Generic;

namespace rfmechanics;

public static class ElfCalmRules
{
    private const string AnimalTag = "animal";

    internal const string SeekingCategory = "animalSeekingRange";

    internal const string BreakCode = "rfmechanics-elfcalm-break";

    private static readonly string[] NotAnimalTags = new string[6] { "rust-creature", "mechanical", "inanimate", "bot", "humanoid", "boss" };

    public const double DefaultFleeStopMargin = 2.0;

    public const double MaxFleeStopMargin = 16.0;

    public static bool IsCreature(string entityCode, bool isPlayer, string[] tags)
    {
        if (isPlayer || string.IsNullOrEmpty(entityCode) || tags == null)
        {
            return false;
        }
        bool result = false;
        foreach (string text in tags)
        {
            if (text == "animal")
            {
                result = true;
            }
            else if (Array.IndexOf(NotAnimalTags, text) >= 0)
            {
                return false;
            }
        }
        return result;
    }

    public static bool BreakExpired(double lastWoundTotalSeconds, double nowTotalSeconds, double breakSeconds)
    {
        if (double.IsNaN(lastWoundTotalSeconds) || double.IsInfinity(lastWoundTotalSeconds) || double.IsNaN(nowTotalSeconds) || double.IsInfinity(nowTotalSeconds) || double.IsNaN(breakSeconds) || double.IsInfinity(breakSeconds))
        {
            return true;
        }
        return nowTotalSeconds - lastWoundTotalSeconds >= breakSeconds;
    }

    public static void PruneExpired(Dictionary<string, double> wounds, List<string> scratch, double nowTotalSeconds, double breakSeconds)
    {
        scratch.Clear();
        foreach (KeyValuePair<string, double> wound in wounds)
        {
            if (BreakExpired(wound.Value, nowTotalSeconds, breakSeconds))
            {
                scratch.Add(wound.Key);
            }
        }
        foreach (string item in scratch)
        {
            wounds.Remove(item);
        }
        scratch.Clear();
    }

    public static bool InShareRange(double elfX, double elfY, double elfZ, double otherX, double otherY, double otherZ, double radius)
    {
        if (double.IsNaN(radius) || double.IsInfinity(radius) || radius <= 0.0)
        {
            return false;
        }
        double num = elfX - otherX;
        double num2 = elfY - otherY;
        double num3 = elfZ - otherZ;
        double num4 = num * num + num2 * num2 + num3 * num3;
        if (double.IsNaN(num4) || double.IsInfinity(num4))
        {
            return false;
        }
        return num4 <= radius * radius;
    }

    public static double CancelValue(double traitEntry)
    {
        if (double.IsNaN(traitEntry) || double.IsInfinity(traitEntry))
        {
            return 0.0;
        }
        return 0.0 - traitEntry;
    }

    public static double ShareValue(double configured)
    {
        if (double.IsNaN(configured) || double.IsInfinity(configured))
        {
            return 0.0;
        }
        return configured;
    }

    public static bool TrySittingEntry(double blended, double sittingRange, double seekingRange, out double entry)
    {
        entry = 0.0;
        if (double.IsNaN(blended) || double.IsInfinity(blended) || double.IsNaN(sittingRange) || double.IsInfinity(sittingRange) || sittingRange < 0.0 || double.IsNaN(seekingRange) || double.IsInfinity(seekingRange) || seekingRange <= 0.0)
        {
            return false;
        }
        double num = sittingRange / seekingRange;
        if (num >= blended)
        {
            return false;
        }
        entry = num - blended;
        return true;
    }

    public static double FleeStopMargin(double configured)
    {
        if (double.IsNaN(configured))
        {
            return 2.0;
        }
        return Math.Max(0.0, Math.Min(16.0, configured));
    }

    public static bool ShouldStopFlee(bool calmTarget, double distance, double seekingRange, float blended, bool sneakingOnGround, double margin)
    {
        float num = (sneakingOnGround ? (blended * 0.6f) : blended);
        if (!calmTarget || num == 1f)
        {
            return false;
        }
        if (double.IsNaN(distance) || double.IsInfinity(distance) || double.IsNaN(seekingRange) || double.IsInfinity(seekingRange) || seekingRange <= 0.0 || float.IsNaN(num) || float.IsInfinity(num))
        {
            return false;
        }
        return distance > seekingRange * (double)Math.Max(0f, num) + FleeStopMargin(margin);
    }

    public static bool IsIgnoredBy(string entityCode, string[] patterns)
    {
        if (string.IsNullOrEmpty(entityCode) || patterns == null)
        {
            return false;
        }
        string text = WithDomain(entityCode.ToLowerInvariant());
        foreach (string text2 in patterns)
        {
            if (!string.IsNullOrEmpty(text2) && WildcardMatch(WithDomain(text2.Trim().ToLowerInvariant()), text))
            {
                return true;
            }
        }
        return false;
    }

    private static string WithDomain(string code)
    {
        if (code.IndexOf(':') < 0)
        {
            return "game:" + code;
        }
        return code;
    }

    private static bool WildcardMatch(string pattern, string text)
    {
        int i = 0;
        int num = 0;
        int num2 = -1;
        int num3 = 0;
        while (num < text.Length)
        {
            if (i < pattern.Length && pattern[i] == '*')
            {
                num2 = i++;
                num3 = num;
                continue;
            }
            if (i < pattern.Length && pattern[i] == text[num])
            {
                i++;
                num++;
                continue;
            }
            if (num2 >= 0)
            {
                i = num2 + 1;
                num = ++num3;
                continue;
            }
            return false;
        }
        for (; i < pattern.Length && pattern[i] == '*'; i++)
        {
        }
        return i == pattern.Length;
    }
}
