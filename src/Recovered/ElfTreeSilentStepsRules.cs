using System;

namespace rfmechanics;

public static class ElfTreeSilentStepsRules
{
    private static readonly string[] logPrefixes = new string[3] { "log-", "logsection-", "lognarrow-" };

    private static readonly string[] leavesPrefixes = new string[2] { "leaves-", "leavesnarrow-" };

    private static readonly string[] branchyPrefixes = new string[1] { "leavesbranchy-" };

    private const string StaticBranchyPath = "leavesbranchystatic";

    public static ElfStepBlockKind KindOf(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return ElfStepBlockKind.Other;
        }
        if (path == "leavesbranchystatic" || HasAnyPrefix(path, branchyPrefixes))
        {
            return ElfStepBlockKind.BranchyLeaves;
        }
        if (HasAnyPrefix(path, leavesPrefixes))
        {
            return ElfStepBlockKind.Leaves;
        }
        if (HasAnyPrefix(path, logPrefixes))
        {
            return ElfStepBlockKind.Log;
        }
        return ElfStepBlockKind.Other;
    }

    public static bool ShouldPlay(bool isElf, bool isSelf, ElfStepBlockKind kind, bool enabled)
    {
        if ((!enabled || !isElf) | isSelf)
        {
            return true;
        }
        return kind == ElfStepBlockKind.Other;
    }

    private static bool HasAnyPrefix(string path, string[] prefixes)
    {
        for (int i = 0; i < prefixes.Length; i++)
        {
            if (path.StartsWith(prefixes[i], StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}
