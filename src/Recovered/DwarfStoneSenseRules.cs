using System;

namespace rfmechanics;

public static class DwarfStoneSenseRules
{
    public static double YawTo(double px, double pz, double tx, double tz)
    {
        return Math.Atan2(tx - px, tz - pz);
    }
}
