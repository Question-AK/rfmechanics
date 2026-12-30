using System;

namespace rfmechanics
{
    public enum GoblinScoutingState
    {
        None,
        CrouchedDarkGround,
        EmptyHandWallClimb,
        OneHandWallClimb,
        Sprinting,
        Standing
    }

    public static class GoblinScoutingRules
    {
        public static float ResolveFactor(bool drifterFamily, bool rangedRotFamily, bool animalFamily, bool dark, bool emittingHeldLight, bool closeContact, bool sneaking, bool onGround, bool freeHandWallClimb, int freeHands, bool sprinting, float baseRange, float rotLevel, RFMechanicsConfig cfg, out GoblinScoutingState state)
        {
            state = GoblinScoutingState.None;
            if (!drifterFamily && !animalFamily)
            {
                return 1f;
            }
            if (!dark | emittingHeldLight | closeContact)
            {
                return 1f;
            }
            if (sneaking & onGround)
            {
                state = GoblinScoutingState.CrouchedDarkGround;
            }
            else if (freeHandWallClimb)
            {
                state = ((freeHands >= 2) ? GoblinScoutingState.EmptyHandWallClimb : GoblinScoutingState.OneHandWallClimb);
            }
            else if (sprinting)
            {
                state = GoblinScoutingState.Sprinting;
            }
            else
            {
                state = GoblinScoutingState.Standing;
            }
            if (drifterFamily)
            {
                double num;
                if (rangedRotFamily)
                {
                    num = cfg.GoblinDarkRangeRangedStanding;
                    if (state == GoblinScoutingState.CrouchedDarkGround)
                    {
                        num = cfg.GoblinDarkRangeRangedCrouched;
                    }
                    else if (state == GoblinScoutingState.EmptyHandWallClimb)
                    {
                        num = cfg.GoblinDarkRangeRangedEmptyHandClimb;
                    }
                    else if (state == GoblinScoutingState.Sprinting)
                    {
                        num = cfg.GoblinDarkRangeRangedSprinting;
                    }
                }
                else
                {
                    num = cfg.GoblinDarkRangeStanding;
                    if (state == GoblinScoutingState.CrouchedDarkGround)
                    {
                        num = cfg.GoblinDarkRangeCrouched;
                    }
                    else if (state == GoblinScoutingState.EmptyHandWallClimb)
                    {
                        num = cfg.GoblinDarkRangeEmptyHandClimb;
                    }
                    else if (state == GoblinScoutingState.Sprinting)
                    {
                        num = cfg.GoblinDarkRangeSprinting;
                    }
                }
                double num2 = num * (1.0 - cfg.GoblinRotSmellRangeFactor * (double)rotLevel);
                if (num2 < cfg.GoblinAlwaysDetectBlocks)
                {
                    num2 = cfg.GoblinAlwaysDetectBlocks;
                }
                if (!(baseRange > 0f))
                {
                    return 1f;
                }
                return (float)(num2 / (double)baseRange);
            }
            float num3 = (float)cfg.GoblinScoutingStandingFactor;
            if (state == GoblinScoutingState.CrouchedDarkGround)
            {
                num3 = (float)cfg.GoblinScoutingCrouchedDarkGroundFactor;
            }
            else if (state == GoblinScoutingState.EmptyHandWallClimb)
            {
                num3 = (float)cfg.GoblinScoutingEmptyHandWallClimbFactor;
            }
            else if (state == GoblinScoutingState.OneHandWallClimb)
            {
                num3 = (float)cfg.GoblinScoutingOneHandWallClimbFactor;
            }
            else if (state == GoblinScoutingState.Sprinting)
            {
                num3 = (float)cfg.GoblinScoutingSprintingFactor;
            }
            if (!animalFamily)
            {
                return num3;
            }
            return MathF.Max(num3, (float)cfg.GoblinScoutingAnimalFactor);
        }

        public static float CombineDetection(float traitFactor, float vanillaSneakFactor, float rfmStateFactor, bool rotFamily, bool dark, bool revealed, bool withinAlwaysDetect, bool emittingHeldLight, double maxStealth)
        {
            if (revealed | withinAlwaysDetect | emittingHeldLight)
            {
                return 1f;
            }
            if (rotFamily)
            {
                if (!dark)
                {
                    return vanillaSneakFactor * rfmStateFactor;
                }
                return rfmStateFactor;
            }
            float num = traitFactor * vanillaSneakFactor * rfmStateFactor;
            float num2 = (float)(1.0 - maxStealth);
            if (!(num < num2))
            {
                return num;
            }
            return num2;
        }

        public static float ForcedSeekingStat(float combined, float vanillaSneakFactor)
        {
            return combined / vanillaSneakFactor;
        }

        public static bool InsideStanceRange(double distance, float baseRange, float stanceFactor)
        {
            if (!(stanceFactor >= 1f))
            {
                return distance <= (double)(baseRange * stanceFactor);
            }
            return true;
        }

        public static long MergeRevealUntil(long existingUntilMs, long candidateUntilMs)
        {
            if (candidateUntilMs <= existingUntilMs)
            {
                return existingUntilMs;
            }
            return candidateUntilMs;
        }

        public static bool MatchesFamily(string? codePath, string[]? roots)
        {
            if (string.IsNullOrEmpty(codePath) || roots == null) return false;
            for (int i = 0; i < roots.Length; i++)
            {
                string root = roots[i];
                if (string.IsNullOrEmpty(root)) continue;
                if (codePath == root || (codePath.Length > root.Length && codePath[root.Length] == '-' && codePath.StartsWith(root))) return true;
            }
            return false;
        }
    }
}
