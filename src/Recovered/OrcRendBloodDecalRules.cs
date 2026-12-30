using System;

namespace rfmechanics;

public static class OrcRendBloodDecalRules
{
    public static double ClampRedShare(double share)
    {
        if (!(share > 0.0))
        {
            return 0.0;
        }
        return Math.Min(share, 1.0);
    }

    public static bool IsRed(double share, double roll)
    {
        return roll < ClampRedShare(share);
    }
}
