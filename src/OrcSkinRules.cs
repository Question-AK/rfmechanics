using System;

namespace rfmechanics
{
    public static class OrcSkinRules
    {
        public const double FlatLossWithin = 0.1;

        public const double FlatLossAbove = 0.2;

        public const double RelativeLossWithin = 0.03;

        public const double RelativeLossAbove = 0.15;

        // Complete vanilla 1.22.6 tin-bronze lamellar profile, ProtectionTier=2.
        // Tier controls weapon-tier loss rates; it is not a percentage or divisor.
        public static double Protect(double damage, int weaponTier)
        {
            return ProtectTiered(damage, weaponTier, 0.6, 0.77, 2);
        }

        public static double ProtectTiered(double damage, int weaponTier, double flat, double relative, int protectionTier)
        {
            if (!Usable(damage))
            {
                return damage;
            }
            int num = Math.Max(0, weaponTier);
            int num2 = Math.Min(num, Math.Max(0, protectionTier));
            int num3 = num - num2;
            double flat2 = flat - (double)num2 * 0.1 - (double)num3 * 0.2;
            double relative2 = relative * Math.Pow(0.97, num2) * Math.Pow(0.85, num3);
            return Apply(damage, flat2, relative2);
        }

        public static double ProtectFixed(double damage, double flat, double relative)
        {
            if (!Usable(damage))
            {
                return damage;
            }
            return Apply(damage, flat, relative);
        }

        private static bool Usable(double damage)
        {
            if (!double.IsNaN(damage) && !double.IsInfinity(damage))
            {
                return damage > 0.0;
            }
            return false;
        }

        private static double Apply(double damage, double flat, double relative)
        {
            double num = Math.Min(1.0, Math.Max(0.0, relative));
            return Math.Max(0.0, damage - Math.Max(0.0, flat)) * (1.0 - num);
        }
    }
}
