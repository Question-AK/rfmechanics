namespace rfmechanics;

public static class GoblinScatterRules
{
    public static double SelfBonus(bool holdsDagger, double selfValue)
    {
        if (!holdsDagger || !(selfValue > 0.0))
        {
            return 0.0;
        }
        return selfValue;
    }

    public static double AllyBonus(double distanceSquared, double range, double allyValue)
    {
        if (!(allyValue > 0.0) || !(range > 0.0))
        {
            return 0.0;
        }
        if (!(distanceSquared <= range * range))
        {
            return 0.0;
        }
        return allyValue;
    }

    public static double RevealSeconds(bool darkRevealEnabled, bool dark, double normalSeconds, double darkSeconds)
    {
        if (!(darkRevealEnabled & dark))
        {
            return normalSeconds;
        }
        return darkSeconds;
    }
}
