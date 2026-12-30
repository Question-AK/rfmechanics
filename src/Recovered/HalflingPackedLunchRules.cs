using System;

namespace rfmechanics;

public static class HalflingPackedLunchRules
{
    public const string MarkKey = "rfmechanics:packedlunch";

    public const string TooltipLangKey = "rfmechanics:packedlunch-tooltip";

    public static PackedLunchRefusal Check(bool enabled, bool isHalfling, bool heldIsMealBowl, float servings, bool alreadyPacked, bool hasWrap)
    {
        if (!enabled)
        {
            return PackedLunchRefusal.Disabled;
        }
        if (!isHalfling)
        {
            return PackedLunchRefusal.NotHalfling;
        }
        if (!heldIsMealBowl)
        {
            return PackedLunchRefusal.NotMeal;
        }
        if (servings <= 0f)
        {
            return PackedLunchRefusal.Empty;
        }
        if (alreadyPacked)
        {
            return PackedLunchRefusal.AlreadyPacked;
        }
        if (!hasWrap)
        {
            return PackedLunchRefusal.NoWrap;
        }
        return PackedLunchRefusal.None;
    }

    public static bool IsWrapCode(string code, string[] wraps)
    {
        if (string.IsNullOrEmpty(code) || wraps == null)
        {
            return false;
        }
        string b = WithDomain(code);
        foreach (string text in wraps)
        {
            if (!string.IsNullOrEmpty(text) && string.Equals(WithDomain(text), b, StringComparison.OrdinalIgnoreCase))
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

    public static float PerishModifier(bool packed, bool isPerish, double perishMul)
    {
        if (!(packed & isPerish))
        {
            return 1f;
        }
        return (float)perishMul;
    }
}
