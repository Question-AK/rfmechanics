namespace rfmechanics;

public static class GoblinDropStrikeRules
{
    public static float Multiplier(bool dropStrike, bool targetIsPlayer, double bonus)
    {
        if ((!dropStrike | targetIsPlayer) || !(bonus > 0.0))
        {
            return 1f;
        }
        return (float)(1.0 + bonus);
    }

    public static bool InLeapWindow(double now, double until)
    {
        return now < until;
    }

    public static bool IsStrike(bool inLandingWindow, bool inAirEnabled, bool inAir, bool inLeapWindow)
    {
        if (!(inLandingWindow | inLeapWindow))
        {
            return inAirEnabled & inAir;
        }
        return true;
    }
}
