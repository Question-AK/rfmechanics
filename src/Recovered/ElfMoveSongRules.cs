using System;

namespace rfmechanics;

public static class ElfMoveSongRules
{
    public const int Reach = 1;

    public const double DefaultMarkSongSeconds = 2.0;

    public const double DefaultMoveSongSeconds = 5.0;

    public static ElfMoveReason SpotReason(ElfMoveSpot spot)
    {
        switch (spot)
        {
        case ElfMoveSpot.Air:
        case ElfMoveSpot.Plant:
        case ElfMoveSpot.Leaves:
            return ElfMoveReason.None;
        case ElfMoveSpot.Fluid:
            return ElfMoveReason.Liquid;
        default:
            return ElfMoveReason.Occupied;
        }
    }

    public static bool InReach(int markX, int markY, int markZ, int destX, int destY, int destZ)
    {
        return InReach(markX, markY, markZ, destX, destY, destZ, 1);
    }

    public static bool InReach(int markX, int markY, int markZ, int destX, int destY, int destZ, int reach)
    {
        int num = Math.Abs(destX - markX);
        int num2 = Math.Abs(destY - markY);
        int num3 = Math.Abs(destZ - markZ);
        if (Math.Max(num, Math.Max(num2, num3)) <= Math.Max(1, reach))
        {
            return (num | num2 | num3) != 0;
        }
        return false;
    }

    public static int PlacedReach(ElfSeason season, int spring, int summer, int autumn, int winter)
    {
        return Math.Max(1, season switch
        {
            ElfSeason.Spring => spring, 
            ElfSeason.Autumn => autumn, 
            ElfSeason.Winter => winter, 
            _ => summer, 
        });
    }

    public static string LangKey(ElfMoveReason reason)
    {
        return reason switch
        {
            ElfMoveReason.NotLiving => "rfmechanics:elfmove-notliving", 
            ElfMoveReason.OutOfReach => "rfmechanics:elfmove-outofreach", 
            ElfMoveReason.Occupied => "rfmechanics:elfmove-occupied", 
            ElfMoveReason.Liquid => "rfmechanics:elfmove-liquid", 
            ElfMoveReason.Claimed => "rfmechanics:elfmove-claimed", 
            ElfMoveReason.CannotPlace => "rfmechanics:elfmove-cannotplace", 
            ElfMoveReason.SongSpent => "rfmechanics:elfmove-songspent", 
            _ => null, 
        };
    }

    public static double SongSeconds(bool movesLog, double markSongSeconds, double moveSongSeconds)
    {
        double num = (movesLog ? moveSongSeconds : markSongSeconds);
        if (double.IsNaN(num) || double.IsInfinity(num) || num <= 0.0)
        {
            if (!movesLog)
            {
                return 2.0;
            }
            return 5.0;
        }
        return num;
    }
}
