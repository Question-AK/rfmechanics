namespace rfmechanics;

public static class FrogWaterRules
{
    public static bool IsFreshWater(string liquidCode, string variantType)
    {
        if (liquidCode == "water")
        {
            return variantType != "salt";
        }
        return false;
    }

    public static double RefillRate(bool enabled, bool swimming, bool wading, bool freshWater, double swimRate, double wadeRate)
    {
        if (!enabled || !freshWater || (!swimming && !wading))
        {
            return 0.0;
        }
        if (!swimming)
        {
            return wadeRate;
        }
        return swimRate;
    }

    public static bool IsSaltContent(string collectibleCodePath)
    {
        return collectibleCodePath?.Contains("salt") ?? false;
    }

    public static bool IsFreshWaterContent(string collectibleCodePath)
    {
        if (collectibleCodePath == null)
        {
            return false;
        }
        if (!(collectibleCodePath == "waterportion"))
        {
            return collectibleCodePath.StartsWith("waterportion-fresh-well-");
        }
        return true;
    }

    public static bool ExemptFromHunger(bool isFrog, bool enabled, bool isSaltScope, float saturation, bool isNoNutritionCategory)
    {
        return ((isFrog & enabled) && !isSaltScope && saturation < 0f) & isNoNutritionCategory;
    }

    public static float ScaleDrinkGain(float gained, double mul)
    {
        if (gained <= 0f)
        {
            return 0f;
        }
        double num;
        if (mul < 0.0)
        {
            num = 0.0;
        }
        else
        {
            num = ((mul > 1.0) ? 1.0 : mul);
        }
        return gained * (float)num;
    }
}
