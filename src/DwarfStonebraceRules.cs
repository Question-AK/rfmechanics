using System;

namespace rfmechanics
{
    public static class DwarfStonebraceRules
    {
        public const double ReductionCap = 0.6;

        public const double DeepActivationCut = 0.3;

        public static double SurfaceDepthFraction(double y, double surfaceY, double fullDepthBlocks)
        {
            if (!IsFinite(y) || !IsFinite(surfaceY) || !IsFinite(fullDepthBlocks) || fullDepthBlocks <= 0.0)
            {
                return 0.0;
            }
            return Clamp((surfaceY - y) / fullDepthBlocks, 0.0, 1.0);
        }

        public static double EnclosureFraction(int[] stoneDistances, double[] faceWeights, int closeDistance, int scanDistance, int requiredFaces)
        {
            if (stoneDistances == null || faceWeights == null || faceWeights.Length != stoneDistances.Length || stoneDistances.Length < requiredFaces || closeDistance < 1 || scanDistance <= closeDistance || requiredFaces < 1)
            {
                return 0.0;
            }
            double[] array = new double[stoneDistances.Length];
            for (int i = 0; i < stoneDistances.Length; i++)
            {
                int num = stoneDistances[i];
                array[i] = ((num >= 1 && num <= scanDistance) ? (Clamp((double)(scanDistance - num) / (double)(scanDistance - closeDistance), 0.0, 1.0) * Fraction(faceWeights[i])) : 0.0);
            }
            Array.Sort(array);
            double num2 = 0.0;
            for (int j = 0; j < requiredFaces; j++)
            {
                num2 += array[array.Length - 1 - j];
            }
            return Clamp(num2 / (double)requiredFaces, 0.0, 1.0);
        }

        public static double Reduction(double depth, double enclosure, double baseReduction, double enclosureWeight, double depthWeight, double cap)
        {
            cap = Clamp(cap, 0.0, 0.6);
            return Clamp(Part(baseReduction, cap) + Part(enclosureWeight, cap) * Fraction(enclosure) + Part(depthWeight, cap) * Fraction(depth), 0.0, cap);
        }

        public static double StoneWeight(string path, bool isOre, bool isStone, string[] rockPrefixes, double placedStoneWeight)
        {
            if (isOre || MatchesStone(path, rockPrefixes))
            {
                return 1.0;
            }
            if (!isStone)
            {
                return 0.0;
            }
            return Fraction(placedStoneWeight);
        }

        public static double FadeToward(double current, double target, double maximumReduction, double elapsedSeconds, double fadeSeconds)
        {
            maximumReduction = Clamp(maximumReduction, 0, 0.60);
            current = Clamp(current, 0, maximumReduction);
            target = Clamp(target, 0, maximumReduction);
            if (target >= current) return target;
            double rate = maximumReduction / Math.Max(0.05, fadeSeconds);
            return Math.Max(target, current - Math.Max(0, elapsedSeconds) * rate);
        }

        public static float ApplyDamage(float postArmorDamage, double reduction)
        {
            if (float.IsNaN(postArmorDamage) || float.IsInfinity(postArmorDamage) || postArmorDamage <= 0) return postArmorDamage;
            return (float)(postArmorDamage * (1 - Clamp(reduction, 0, 0.60)));
        }

        public static double VignetteFraction(double cut)
        {
            if (!IsFinite(cut))
            {
                return 0.0;
            }
            return Clamp(cut / 0.6, 0.0, 1.0);
        }

        public static int ActivationBand(double cut)
        {
            if (!IsFinite(cut) || !(cut > 0.3))
            {
                return 1;
            }
            return 2;
        }

        public static bool IsPhysicalAttack(bool physicalAttackType, bool attackerProvenance)
        {
            return physicalAttackType && attackerProvenance;
        }

        public static bool MatchesStone(string path, string[] prefixes)
        {
            if (string.IsNullOrEmpty(path) || prefixes == null) return false;
            for (int i = 0; i < prefixes.Length; i++)
                if (!string.IsNullOrEmpty(prefixes[i]) && path.StartsWith(prefixes[i], StringComparison.Ordinal)) return true;
            return false;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static double Fraction(double value)
        {
            if (!IsFinite(value))
            {
                return 0.0;
            }
            return Clamp(value, 0.0, 1.0);
        }

        private static double Part(double value, double cap)
        {
            if (!IsFinite(value))
            {
                return 0.0;
            }
            return Clamp(value, 0.0, cap);
        }

        private static double Clamp(double value, double minimum, double maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }
    }
}
