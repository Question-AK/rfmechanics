using System;
using System.Collections.Generic;

namespace rfmechanics;

public static class ElfLogRotateRules
{
    public const int ShiftBit = 1;

    public const int CtrlBit = 2;

    public const int AltBit = 4;

    public const double ReachTolerance = 0.5;

    public const double MaxReach = 5.0;

    private const string GrownLogPrefix = "log-grown-";

    private static readonly string[] Rotations = new string[3] { "ud", "ns", "we" };

    public static bool IsTap(double heldMs, double engageDelayMs)
    {
        if (heldMs > 0.0)
        {
            return heldMs < engageDelayMs;
        }
        return false;
    }

    public static int ModifierMask(bool shift, bool ctrl, bool alt)
    {
        return (int)((shift ? 1u : 0u) | (uint)(ctrl ? 2 : 0)) | (alt ? 4 : 0);
    }

    public static bool ChordBlocks(int heldMask, IList<int> otherBindingMasks)
    {
        if (heldMask == 0)
        {
            return false;
        }
        for (int i = 0; i < otherBindingMasks.Count; i++)
        {
            if (otherBindingMasks[i] != 0 && otherBindingMasks[i] == heldMask)
            {
                return true;
            }
        }
        return false;
    }

    public static double Reach(double pickingRange)
    {
        return Math.Min(pickingRange + 0.5, 5.0);
    }

    public static bool InReach(double eyeX, double eyeY, double eyeZ, int blockX, int blockY, int blockZ, double pickingRange)
    {
        double num = Gap(eyeX, blockX);
        double num2 = Gap(eyeY, blockY);
        double num3 = Gap(eyeZ, blockZ);
        double num4 = Reach(pickingRange);
        return num * num + num2 * num2 + num3 * num3 <= num4 * num4;
    }

    private static double Gap(double value, int cell)
    {
        if (value < (double)cell)
        {
            return (double)cell - value;
        }
        if (value > (double)(cell + 1))
        {
            return value - (double)cell - 1.0;
        }
        return 0.0;
    }

    public static bool IsGrownLogPath(string path)
    {
        return path?.StartsWith("log-grown-", StringComparison.Ordinal) ?? false;
    }

    public static string? NextRotation(string rotation)
    {
        int num = Array.IndexOf(Rotations, rotation);
        if (num >= 0)
        {
            return Rotations[(num + 1) % Rotations.Length];
        }
        return null;
    }

    public static ElfLogRotateVerdict Evaluate(bool hasTrait, bool enabled, bool inStance, bool handEmpty, bool inReach, bool isGrownLog, bool hasAccess)
    {
        if (!hasTrait)
        {
            return ElfLogRotateVerdict.NotElf;
        }
        if (!enabled)
        {
            return ElfLogRotateVerdict.Disabled;
        }
        if (inStance)
        {
            return ElfLogRotateVerdict.InStance;
        }
        if (!handEmpty)
        {
            return ElfLogRotateVerdict.HandNotEmpty;
        }
        if (!inReach)
        {
            return ElfLogRotateVerdict.OutOfReach;
        }
        if (!isGrownLog)
        {
            return ElfLogRotateVerdict.NotGrownLog;
        }
        if (!hasAccess)
        {
            return ElfLogRotateVerdict.NoAccess;
        }
        return ElfLogRotateVerdict.Allowed;
    }
}
