using System;

namespace rfmechanics;

public static class ElfLivingLogsRules
{
    private const string PlacedLogPrefix = "log-placed-";

    private static readonly string[] GrownLeafPrefixes = new string[4] { "leaves-grown", "leavesbranchy-grown", "leavesnarrow-grown", "leavesbranchystatic-grown" };

    public const int CanopyMargin = 1;

    public const int CanopyReach = 12;

    public static bool InCanopyReach(int rootX, int rootZ, int x, int z)
    {
        if (Math.Abs(x - rootX) <= 12)
        {
            return Math.Abs(z - rootZ) <= 12;
        }
        return false;
    }

    public static bool IsPlacedLogPath(string path)
    {
        return path?.StartsWith("log-placed-", StringComparison.Ordinal) ?? false;
    }

    public static bool IsGrownLeafPath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }
        for (int i = 0; i < GrownLeafPrefixes.Length; i++)
        {
            if (path.StartsWith(GrownLeafPrefixes[i], StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    public static bool SameWood(string placedWood, string neighbourWood)
    {
        if (!string.IsNullOrEmpty(placedWood))
        {
            return string.Equals(placedWood, neighbourWood, StringComparison.Ordinal);
        }
        return false;
    }

    public static ElfLivingLogVerdict Gate(bool enabled, bool placerIsElf, string placedPath, bool grownVariantExists)
    {
        if (!enabled)
        {
            return ElfLivingLogVerdict.Disabled;
        }
        if (!placerIsElf)
        {
            return ElfLivingLogVerdict.NotElf;
        }
        if (!IsPlacedLogPath(placedPath))
        {
            return ElfLivingLogVerdict.NotPlacedLog;
        }
        if (!grownVariantExists)
        {
            return ElfLivingLogVerdict.NoGrownVariant;
        }
        return ElfLivingLogVerdict.Living;
    }

    public static ElfLivingLogVerdict Join(TreeExtent tree, int x, int y, int z)
    {
        if (tree == null)
        {
            return ElfLivingLogVerdict.NotJoined;
        }
        if (!tree.HasLeaf || !tree.HasLog)
        {
            return ElfLivingLogVerdict.NoLeaves;
        }
        if (!tree.Holds(x, y, z))
        {
            return ElfLivingLogVerdict.OutsideCanopy;
        }
        return ElfLivingLogVerdict.Living;
    }

    public static ElfLivingLogVerdict Evaluate(bool enabled, bool placerIsElf, string placedPath, bool grownVariantExists, TreeExtent tree, int x, int y, int z)
    {
        ElfLivingLogVerdict elfLivingLogVerdict = Gate(enabled, placerIsElf, placedPath, grownVariantExists);
        if (elfLivingLogVerdict == ElfLivingLogVerdict.Living)
        {
            return Join(tree, x, y, z);
        }
        return elfLivingLogVerdict;
    }
}
