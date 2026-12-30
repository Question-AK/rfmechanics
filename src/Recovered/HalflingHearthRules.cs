namespace rfmechanics;

public static class HalflingHearthRules
{
    public static bool ShouldHalve(bool sitting, bool heatNearby)
    {
        return !(sitting & heatNearby);
    }

    public static bool CountsAsHeat(float heatStrength)
    {
        return heatStrength > 0f;
    }
}
