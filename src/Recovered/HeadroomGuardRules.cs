namespace rfmechanics;

public static class HeadroomGuardRules
{
    public const double NoCeiling = double.MaxValue;

    public const double MinCeilingRise = 1.0;

    public static bool Applies(bool enabled, double standingHeight, double minStandingHeight)
    {
        if (enabled)
        {
            return standingHeight > minStandingHeight;
        }
        return false;
    }

    public static double LowerCeiling(double clearance, double feetY, double boxBottomY)
    {
        double num = boxBottomY - feetY;
        if (num < 0.999)
        {
            return clearance;
        }
        if (!(num < clearance))
        {
            return clearance;
        }
        return num;
    }

    public static bool StandFits(double standingHeight, double clearance)
    {
        return standingHeight <= clearance + 0.0001;
    }

    public static bool CanStandUp(bool vanillaCanStandUp, bool applies, double standingHeight, double clearance)
    {
        if (!applies)
        {
            return vanillaCanStandUp;
        }
        if (vanillaCanStandUp)
        {
            return StandFits(standingHeight, clearance);
        }
        return false;
    }

    public static double ClampEye(double eyeHeight, bool applies, double clearance, double margin)
    {
        if (!applies || clearance == double.MaxValue)
        {
            return eyeHeight;
        }
        double num = clearance - margin;
        if (!(eyeHeight > num))
        {
            return eyeHeight;
        }
        return num;
    }
}
