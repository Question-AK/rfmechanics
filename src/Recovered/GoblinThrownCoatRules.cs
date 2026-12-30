namespace rfmechanics;

public static class GoblinThrownCoatRules
{
    public static bool Marks(bool enabled, bool damaged, int coatHitsLeft)
    {
        if (enabled & damaged)
        {
            return coatHitsLeft > 0;
        }
        return false;
    }

    public static int CoatAfter(bool enabled, bool damaged, int coatHitsLeft)
    {
        if (!Marks(enabled, damaged, coatHitsLeft))
        {
            return coatHitsLeft;
        }
        return coatHitsLeft - 1;
    }
}
