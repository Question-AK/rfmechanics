using System;

namespace rfmechanics;

public static class OrcFistRules
{
    public const int Lean = 0;

    public const int Standard = 1;

    public const int Bulky = 2;

    public const double VanillaFistBase = 0.5;

    public static double BaseDamage(int band, double lean, double standard, double bulky)
    {
        return band switch
        {
            1 => standard, 
            2 => bulky, 
            _ => lean, 
        };
    }

    public static double FistDamage(double vanillaDamage, double orcBase)
    {
        if (double.IsNaN(vanillaDamage) || double.IsInfinity(vanillaDamage) || vanillaDamage <= 0.0)
        {
            return vanillaDamage;
        }
        if (double.IsNaN(orcBase) || double.IsInfinity(orcBase) || orcBase < 0.0)
        {
            return vanillaDamage;
        }
        return vanillaDamage / 0.5 * orcBase;
    }

    public static bool AddsKnockback(int band, bool fist, bool twoHandedStance, bool leftHandEmpty)
    {
        if (band == 2)
        {
            if (!fist)
            {
                return twoHandedStance & leftHandEmpty;
            }
            return true;
        }
        return false;
    }

    public static double Knockback(double current, double bulkyAdd)
    {
        if (double.IsNaN(bulkyAdd) || double.IsInfinity(bulkyAdd))
        {
            return current;
        }
        return current + Math.Max(0.0, bulkyAdd);
    }

    public static double HitPitch(int band, double bulkyPitch)
    {
        if (band != 2 || !(bulkyPitch > 0.0))
        {
            return 1.0;
        }
        return bulkyPitch;
    }
}
