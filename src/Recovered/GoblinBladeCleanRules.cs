namespace rfmechanics;

public static class GoblinBladeCleanRules
{
    public static bool ShouldClean(bool enabled, int hitsLeft, bool earthInAim)
    {
        if (enabled & earthInAim)
        {
            return !GoblinCoatRules.IsEmpty(hitsLeft);
        }
        return false;
    }

    public static int Clean(int hitsLeft, bool earthInAim)
    {
        if (!earthInAim)
        {
            return hitsLeft;
        }
        return GoblinCoatRules.Consume(hitsLeft);
    }

    public static bool CooldownReady(long nowMs, long lastMs, int cooldownMs)
    {
        return nowMs - lastMs >= cooldownMs;
    }
}
