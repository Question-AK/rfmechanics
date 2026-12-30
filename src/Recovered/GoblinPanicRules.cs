namespace rfmechanics;

public static class GoblinPanicRules
{
    public static bool CountsAsChase(bool ownerIsPlayer, bool seekOrMeleeTask, bool targetsGoblin)
    {
        return !ownerIsPlayer & seekOrMeleeTask & targetsGoblin;
    }

    public static bool IsUnprovoked(long provokedAgoMs, long provokedWindowMs)
    {
        return provokedAgoMs >= provokedWindowMs;
    }

    public static bool ShouldStart(bool targeted, long provokedAgoMs, long provokedWindowMs, long cooldownLeftMs, bool mounted, bool swimming, bool enabled)
    {
        if ((enabled & targeted) && IsUnprovoked(provokedAgoMs, provokedWindowMs) && cooldownLeftMs <= 0 && !mounted)
        {
            return !swimming;
        }
        return false;
    }

    public static bool ShouldEnd(long elapsedMs, long durationMs, bool stillTargeted, bool goblinDealtDamage)
    {
        if (!goblinDealtDamage && stillTargeted)
        {
            return elapsedMs >= durationMs;
        }
        return true;
    }

    public static long CooldownLeftMs(bool hasStarted, long lastStartMs, long nowMs, long cooldownMs)
    {
        if (!hasStarted)
        {
            return 0L;
        }
        long num = lastStartMs + cooldownMs - nowMs;
        if (num <= 0)
        {
            return 0L;
        }
        return num;
    }

    public static double ChaseMargin(double baseSprintBlocksPerSecond, double gain, double chaserBlocksPerSecond)
    {
        if (!(chaserBlocksPerSecond > 0.0))
        {
            return 0.0;
        }
        return baseSprintBlocksPerSecond * (1.0 + gain) / chaserBlocksPerSecond - 1.0;
    }
}
