using System;

namespace rfmechanics;

public static class ElfWoodHarvestRules
{
    public static ElfWoodHarvestVerdict Evaluate(bool hasUseAccess, int woodCount, double? lastHarvestHours, double nowHours, int decayedChunkCount, bool recoveryPaused, int minTreeBlocks, double treeDays, int chunkBudget)
    {
        if (!hasUseAccess)
        {
            return ElfWoodHarvestVerdict.NoAccess;
        }
        if (woodCount < minTreeBlocks)
        {
            return ElfWoodHarvestVerdict.TooSmall;
        }
        if (IsTreeRecovering(lastHarvestHours, nowHours, treeDays, recoveryPaused))
        {
            return ElfWoodHarvestVerdict.Recovering;
        }
        if (decayedChunkCount >= chunkBudget)
        {
            return ElfWoodHarvestVerdict.GroveExhausted;
        }
        return ElfWoodHarvestVerdict.Allowed;
    }

    public static ElfWoodHarvestVerdict EvaluateScaled(bool hasUseAccess, bool rooted, int woodCount, int minTreeBlocks, bool countSpent)
    {
        if (!hasUseAccess)
        {
            return ElfWoodHarvestVerdict.NoAccess;
        }
        if (!rooted)
        {
            return ElfWoodHarvestVerdict.Recovering;
        }
        if (woodCount < minTreeBlocks)
        {
            return ElfWoodHarvestVerdict.TooSmall;
        }
        if (!countSpent)
        {
            return ElfWoodHarvestVerdict.Allowed;
        }
        return ElfWoodHarvestVerdict.Recovering;
    }

    public static ElfSongAction Gate(bool hasTrait, bool stanceOnly, bool inStance, bool handEmpty, bool targetIsLivingLog, bool sneak)
    {
        return Gate(hasTrait, stanceOnly, inStance, handEmpty, targetIsLivingLog, targetIsPlacedLog: false, sneak);
    }

    public static ElfSongAction Gate(bool hasTrait, bool stanceOnly, bool inStance, bool handEmpty, bool targetIsLivingLog, bool targetIsPlacedLog, bool sneak)
    {
        if (!hasTrait || !handEmpty || !(targetIsLivingLog | targetIsPlacedLog))
        {
            return ElfSongAction.None;
        }
        if (stanceOnly && !inStance)
        {
            return ElfSongAction.None;
        }
        if (!sneak || targetIsPlacedLog)
        {
            return ElfSongAction.Move;
        }
        return ElfSongAction.Take;
    }

    public static double HoldSeconds(double songSeconds, double seasonFactor)
    {
        return Math.Max(0.0, songSeconds * seasonFactor);
    }

    public static bool IsTreeRecovering(double? lastHarvestHours, double nowHours, double treeDays, bool recoveryPaused)
    {
        if (!lastHarvestHours.HasValue)
        {
            return false;
        }
        if (recoveryPaused)
        {
            return true;
        }
        return CooldownRemainingHours(lastHarvestHours.Value, nowHours, treeDays) > 0.0;
    }

    public static double CooldownRemainingHours(double lastHarvestHours, double nowHours, double treeDays)
    {
        return Math.Max(0.0, lastHarvestHours + treeDays * 24.0 - nowHours);
    }
}
