namespace rfmechanics;

public static class HalflingStateRules
{
    public static HalflingState Evaluate(HalflingState current, double saturationFraction, double[] levelFractions, double hungryEnter, double hungryClear, double wellFedLevel, double wellFedClearLevel, int wellFedMinCategories)
    {
        double num = ((current == HalflingState.Hungry) ? hungryClear : hungryEnter);
        if (saturationFraction < num)
        {
            return HalflingState.Hungry;
        }
        double limit = ((current == HalflingState.WellFed) ? wellFedClearLevel : wellFedLevel);
        if (CountAtLeast(levelFractions, limit) < wellFedMinCategories)
        {
            return HalflingState.Fed;
        }
        return HalflingState.WellFed;
    }

    public static int CountAtLeast(double[] fractions, double limit)
    {
        int num = 0;
        for (int i = 0; i < fractions.Length; i++)
        {
            if (fractions[i] >= limit)
            {
                num++;
            }
        }
        return num;
    }
}
