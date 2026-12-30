using System;

namespace rfmechanics;

public static class OrcBloodedFearRules
{
    public static double FleeRange(double seekingRange, double rangeMul)
    {
        if (!(rangeMul > 1.0))
        {
            return seekingRange;
        }
        return seekingRange * rangeMul;
    }

    public static bool IsPrey(bool fleesPlayersUngated, bool huntsPlayersUngated)
    {
        if (fleesPlayersUngated)
        {
            return !huntsPlayersUngated;
        }
        return false;
    }

    public static bool IsTame(int generation, bool tamedType, bool owned)
    {
        return (generation > 0) | tamedType | owned;
    }

    public static bool IsVanillaWolf(string domain, string path)
    {
        return IsVanilla(domain, path, "wolf");
    }

    public static bool IsVanillaBear(string domain, string path)
    {
        return IsVanilla(domain, path, "bear");
    }

    private static bool IsVanilla(string domain, string path, string family)
    {
        if (domain != "game" || path == null)
        {
            return false;
        }
        if (!(path == family))
        {
            return path.StartsWith(family + "-", StringComparison.Ordinal);
        }
        return true;
    }

    public static bool BearFlees(long bearId, long orcId, long bloodedStartMs, double chance)
    {
        if (!(chance > 0.0))
        {
            return false;
        }
        if (chance >= 1.0)
        {
            return true;
        }
        return Roll(bearId, orcId, bloodedStartMs) < chance;
    }

    public static double Roll(long bearId, long orcId, long bloodedStartMs)
    {
        return (double)(Mix(Mix(Mix((ulong)bearId) ^ (ulong)orcId) ^ (ulong)bloodedStartMs) >> 11) * 1.1102230246251565E-16;
    }

    private static ulong Mix(ulong x)
    {
        x += 11400714819323198485uL;
        x = (x ^ (x >> 30)) * 13787848793156543929uL;
        x = (x ^ (x >> 27)) * 10723151780598845931uL;
        return x ^ (x >> 31);
    }

    public static bool HoldsAttack(bool bloodedOrc, bool vanillaWolf, bool fleeingBear, bool tame, bool attackTask, bool hitByOrc)
    {
        if (((!bloodedOrc | tame) || !attackTask) | hitByOrc)
        {
            return false;
        }
        return vanillaWolf | fleeingBear;
    }

    public static bool OutsideVanillaRange(double distSq, double vanillaRange)
    {
        return distSq >= vanillaRange * vanillaRange;
    }

    public static bool ScareCanStart(bool isPlayer, bool alive, bool tame, bool hasFleeTask)
    {
        return ((!isPlayer & alive) && !tame) & hasFleeTask;
    }
}
