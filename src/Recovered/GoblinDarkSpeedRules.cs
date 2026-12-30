namespace rfmechanics;

public static class GoblinDarkSpeedRules
{
    public const double VanillaSneakFactor = 0.35;

    public static bool SneakBonusActive(bool enabled, bool sneaking, bool dark, bool heldLight)
    {
        if (enabled & sneaking & dark)
        {
            return !heldLight;
        }
        return false;
    }

    public static bool CrawlBonusActive(bool enabled, bool crawling, bool dark, bool heldLight)
    {
        if (enabled & crawling & dark)
        {
            return !heldLight;
        }
        return false;
    }

    public static double WalkSpeed(double walkspeedStat, double timeOfDayDelta, double darknessDelta, bool sneaking, double sneakSpeedStat)
    {
        double num = walkspeedStat + timeOfDayDelta + darknessDelta;
        if (!sneaking)
        {
            return num;
        }
        return 0.35 * num * sneakSpeedStat;
    }

    public static double CrawlExtraDelta(double speedFactor, double walkspeedWithoutOwn, double darknessDelta)
    {
        double num = walkspeedWithoutOwn + darknessDelta;
        if (!(speedFactor > 1.0) || !(num > 0.0))
        {
            return 0.0;
        }
        return (speedFactor - 1.0) * num;
    }
}
