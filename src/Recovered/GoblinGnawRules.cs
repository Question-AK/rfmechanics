namespace rfmechanics;

public static class GoblinGnawRules
{
    public static bool IsSmallEnough(double x, double y, double max)
    {
        return x * x * y <= max;
    }

    public static double Satiety(double baseSatiety, double hoursDead, double perHour, double cap)
    {
        double num = ((hoursDead > 0.0 && perHour > 0.0) ? (hoursDead * perHour) : 0.0);
        if (num > cap)
        {
            num = ((cap > 0.0) ? cap : 0.0);
        }
        return ((baseSatiety > 0.0) ? baseSatiety : 0.0) + num;
    }

    public static string FirstBoneDrop(string[] dropPaths)
    {
        if (dropPaths == null)
        {
            return null;
        }
        foreach (string text in dropPaths)
        {
            if (text != null && (text == "bone" || text.StartsWith("bone-")))
            {
                return text;
            }
        }
        return null;
    }

    public static long BoneSpawnedMs(long nowMs, double noPickupSeconds)
    {
        long num = (long)(noPickupSeconds * 1000.0) - 1000;
        if (num <= 0)
        {
            return nowMs;
        }
        return nowMs + num;
    }

    public static bool HoldReady(double held, double need)
    {
        return held >= need;
    }
}
