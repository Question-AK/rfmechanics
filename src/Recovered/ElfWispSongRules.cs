using System;

namespace rfmechanics;

public static class ElfWispSongRules
{
    public const string DefaultSound = "game:sounds/voice/harp";

    public const int MinNotes = 2;

    public const int MaxNotes = 6;

    public const int MaxJoiners = 3;

    public const double MinInterval = 5.0;

    public const double MaxInterval = 300.0;

    public const double DefaultIntervalMin = 20.0;

    public const double DefaultIntervalMax = 40.0;

    public const double MinVolume = 0.1;

    public const double MaxVolume = 0.5;

    public const double MinGap = 0.2;

    public const double MaxGap = 3.0;

    public const double DefaultGapMin = 0.3;

    public const double DefaultGapMax = 1.2;

    public const double TailSeconds = 1.0;

    public const double DefaultJoinRange = 12.0;

    public const double MaxJoinRange = 16.0;

    public const double MinRoamRadius = 0.5;

    public const double MaxRoamRadius = 8.0;

    public const double MaxRoamHeight = 8.0;

    public const double MaxDartReach = 4.0;

    public const double MinDriftSeconds = 1.0;

    public const double MaxDriftSeconds = 30.0;

    public const double SiteDistanceMin = 4.0;

    public const double SiteDistanceMax = 6.0;

    public const double LogOffset = 0.55;

    public const double MaxLingerSeconds = 30.0;

    public const double ArrivalDistance = 0.3;

    public const double RoamSmoothSeconds = 0.5;

    public const double MaxHarmonyShare = 0.8;

    public const double MinHarmonyGap = 0.5;

    public const double MaxHarmonyGap = 30.0;

    public const double MaxJoinSeconds = 300.0;

    public const double JoinRetrySeconds = 2.0;

    private static bool Finite(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
    }

    private static double Clamp(double value, double min, double max, double fallback)
    {
        if (!Finite(value))
        {
            return fallback;
        }
        if (!(value < min))
        {
            if (!(value > max))
            {
                return value;
            }
            return max;
        }
        return min;
    }

    public static double Interval(ElfWispSongSettings s, int seed)
    {
        double num = Clamp(s.IntervalMin, 5.0, 300.0, 20.0);
        double num2 = Math.Max(num, Clamp(s.IntervalMax, 5.0, 300.0, 40.0));
        return num + (num2 - num) * ElfWispChimeRules.Unit(seed, 0);
    }

    public static int Notes(ElfWispSongSettings s, int seed)
    {
        int num = Math.Max(2, Math.Min(6, s.NotesMin));
        int num2 = Math.Max(num, Math.Min(6, s.NotesMax));
        return Math.Min(num2, num + (int)(ElfWispChimeRules.Unit(seed, 1) * (double)(num2 - num + 1)));
    }

    public static double Volume(ElfWispSongSettings s, int seed)
    {
        double num = Clamp(s.VolumeMin, 0.1, 0.5, 0.1);
        double num2 = Math.Max(num, Clamp(s.VolumeMax, 0.1, 0.5, 0.5));
        return num + (num2 - num) * ElfWispChimeRules.Unit(seed, 2);
    }

    public static double Gap(ElfWispSongSettings s, int seed, int index)
    {
        double num = Clamp(s.GapMin, 0.2, 3.0, 0.3);
        double num2 = Math.Max(num, Clamp(s.GapMax, 0.2, 3.0, 1.2));
        return num + (num2 - num) * ElfWispChimeRules.Unit(seed, 10 + index);
    }

    public static double NoteDelay(ElfWispSongSettings s, int seed, int index)
    {
        double num = 0.0;
        for (int i = 1; i <= index; i++)
        {
            num += Gap(s, seed, i);
        }
        return num;
    }

    public static double DittySeconds(ElfWispSongSettings s, int seed)
    {
        return NoteDelay(s, seed, Notes(s, seed) - 1) + 1.0;
    }

    public static int Walk(ElfSeason season, ElfWispChimeSettings chime, int seed)
    {
        return ElfWispChimeRules.PhraseSeed(season, chime, seed);
    }

    public static bool Silent(bool calmHidden, bool leaving, bool alarming, bool ownSong)
    {
        return calmHidden | leaving | alarming | ownSong;
    }

    public static bool Closer(double distance, double best, double range)
    {
        if (Finite(distance) && Finite(range) && distance <= range)
        {
            return distance < best;
        }
        return false;
    }

    public static int Nearest(double[] distances, int count, double range)
    {
        int result = -1;
        double best = double.PositiveInfinity;
        for (int i = 0; i < count && i < distances.Length; i++)
        {
            if (Closer(distances[i], best, range))
            {
                best = distances[i];
                result = i;
            }
        }
        return result;
    }

    public static int JoinCount(ElfWispSongSettings s)
    {
        return Math.Max(0, Math.Min(3, s.JoinMax));
    }

    public static double JoinRange(ElfWispSongSettings s)
    {
        return Clamp(s.JoinRange, 0.0, 16.0, 12.0);
    }

    public static bool CanJoin(double distance, int joined, ElfWispSongSettings s)
    {
        if (Finite(distance) && joined < JoinCount(s))
        {
            return distance <= JoinRange(s);
        }
        return false;
    }

    public static void LogSite(int logX, int logY, int logZ, double normalX, double normalY, double normalZ, out double x, out double y, out double z)
    {
        x = (double)logX + 0.5 + normalX * 0.55;
        y = (double)logY + 0.5 + normalY * 0.55;
        z = (double)logZ + 0.5 + normalZ * 0.55;
    }

    public static double SiteDistance(int seed)
    {
        return 4.0 + 2.0 * ElfWispChimeRules.Unit(seed, 60);
    }

    public static void FallbackSite(double bodyX, double bodyY, double bodyZ, double yaw, int seed, out double x, out double y, out double z)
    {
        double num = (Finite(yaw) ? SiteDistance(seed) : 0.0);
        double num2 = (Finite(yaw) ? yaw : 0.0);
        x = bodyX + Math.Sin(num2) * num;
        y = bodyY;
        z = bodyZ + Math.Cos(num2) * num;
    }

    private static double RadiusLow(ElfWispSongSettings s)
    {
        return Clamp(s.RoamRadiusMin, 0.5, 8.0, 1.5);
    }

    private static double RadiusHigh(ElfWispSongSettings s)
    {
        return Math.Max(RadiusLow(s), Clamp(s.RoamRadiusMax, 0.5, 8.0, 5.0));
    }

    private static double HeightLow(ElfWispSongSettings s)
    {
        return Clamp(s.RoamHeightMin, 0.0, 8.0, 0.5);
    }

    private static double HeightHigh(ElfWispSongSettings s)
    {
        return Math.Max(HeightLow(s), Clamp(s.RoamHeightMax, 0.0, 8.0, 4.0));
    }

    public static void RoamGoal(ElfWispSongSettings s, int serial, int n, out double dx, out double dy, out double dz)
    {
        double num = Math.PI * 2.0 * ElfWispChimeRules.Unit(serial, 300 + 8 * n);
        double num2 = RadiusLow(s) + (RadiusHigh(s) - RadiusLow(s)) * ElfWispChimeRules.Unit(serial, 301 + 8 * n);
        dx = Math.Sin(num) * num2;
        dz = Math.Cos(num) * num2;
        dy = HeightLow(s) + (HeightHigh(s) - HeightLow(s)) * ElfWispChimeRules.Unit(serial, 302 + 8 * n);
    }

    public static void ClampRoam(ElfWispSongSettings s, double dx, double dy, double dz, out double x, out double y, out double z)
    {
        double num = Math.Sqrt(dx * dx + dz * dz);
        double num2 = RadiusHigh(s);
        double num3 = ((num > num2 && num > 0.0) ? (num2 / num) : 1.0);
        x = dx * num3;
        z = dz * num3;
        y = Math.Max(HeightLow(s), Math.Min(HeightHigh(s), dy));
    }

    public static bool IsDart(ElfWispSongSettings s, int serial, int n)
    {
        if (n > 0)
        {
            return ElfWispChimeRules.Unit(serial, 303 + 8 * n) < Clamp(s.DartChance, 0.0, 1.0, 0.25);
        }
        return false;
    }

    public static void DartGoal(ElfWispSongSettings s, int serial, int n, double fromX, double fromY, double fromZ, out double dx, out double dy, out double dz)
    {
        double num = Clamp(s.DartReach, 0.0, 4.0, 1.2) * (0.5 + 0.5 * ElfWispChimeRules.Unit(serial, 304 + 8 * n));
        double num2 = Math.PI * 2.0 * ElfWispChimeRules.Unit(serial, 305 + 8 * n);
        double num3 = (2.0 * ElfWispChimeRules.Unit(serial, 306 + 8 * n) - 1.0) * num;
        ClampRoam(s, fromX + Math.Sin(num2) * num, fromY + num3, fromZ + Math.Cos(num2) * num, out dx, out dy, out dz);
    }

    public static double DriftGap(ElfWispSongSettings s, int serial, int n)
    {
        return Clamp(s.DriftSeconds, 1.0, 30.0, 4.0) * (0.6 + 0.8 * ElfWispChimeRules.Unit(serial, 307 + 8 * n));
    }

    public static double HoldSeconds(ElfWispSongSettings s, int serial, int n, bool dart)
    {
        double num = DriftGap(s, serial, n);
        if (!dart)
        {
            return num;
        }
        return 0.3 * num;
    }

    public static double ApproachSpeed(double speed, double distance)
    {
        return speed * Math.Min(1.0, 0.2 + distance / 3.0);
    }

    public static double TravelSpeed(ElfWispSongSettings s, bool dart)
    {
        if (!dart)
        {
            return Clamp(s.DriftSpeed, 0.1, 8.0, 0.9);
        }
        return Clamp(s.JoinSpeed, 0.5, 16.0, 4.0);
    }

    public static double LingerSeconds(ElfWispSongSettings s, int serial)
    {
        double num = Clamp(s.LingerMin, 0.0, 30.0, 2.0);
        double num2 = Math.Max(num, Clamp(s.LingerMax, 0.0, 30.0, 4.0));
        return num + (num2 - num) * ElfWispChimeRules.Unit(serial, 61);
    }

    public static bool LingerDone(double now, double leaveAt)
    {
        if (leaveAt > 0.0)
        {
            return now >= leaveAt;
        }
        return false;
    }

    public static double HarmonyVolume(ElfWispSongSettings s, double songVolume)
    {
        double num = Clamp(s.HarmonyShare, 0.0, 0.8, 0.5);
        return (Finite(songVolume) ? Math.Max(0.0, Math.Min(1.0, songVolume)) : 0.0) * num;
    }

    public static double HarmonyGap(ElfWispSongSettings s, int seed, int index)
    {
        double num = Clamp(s.HarmonyGapMin, 0.5, 30.0, 1.5);
        double num2 = Math.Max(num, Clamp(s.HarmonyGapMax, 0.5, 30.0, 4.0));
        return num + (num2 - num) * ElfWispChimeRules.Unit(seed, 200 + index);
    }

    public static int SongNote(double elapsedSeconds, double noteSeconds)
    {
        if (!Finite(elapsedSeconds) || !Finite(noteSeconds) || noteSeconds <= 0.0 || elapsedSeconds < 0.0)
        {
            return 0;
        }
        return (int)Math.Min(1073741823.0, elapsedSeconds / noteSeconds);
    }

    public static int HarmonySemitones(int songSeed, int songNote)
    {
        return ElfSongVoiceRules.NoteSemitones(songSeed, songNote + 1);
    }

    public static bool JoinExpired(double joinedSeconds)
    {
        if (Finite(joinedSeconds))
        {
            return joinedSeconds > 300.0;
        }
        return true;
    }
}
