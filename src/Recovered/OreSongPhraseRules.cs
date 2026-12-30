using System;

namespace rfmechanics;

public static class OreSongPhraseRules
{
    public const int VoiceClipMs = 4200;

    public const int KnockMs = 450;

    public const int EndCueMs = 950;

    public const int MinListenMs = 5000;

    public const int MaxListenMs = 60000;

    public const int FirstVoiceMs = 1000;

    private static readonly int[] Allowed = new int[9] { -7, -5, -2, 0, 3, 5, 7, 10, 12 };

    public static double PitchFor(int semitones)
    {
        return Math.Pow(2.0, (double)semitones / 12.0);
    }

    public static int SnapSemitone(int semitones)
    {
        int num = Allowed[0];
        int[] allowed = Allowed;
        foreach (int num2 in allowed)
        {
            if (Math.Abs(num2 - semitones) < Math.Abs(num - semitones))
            {
                num = num2;
            }
        }
        return num;
    }

    public static int[] OrderVoices(int[] semitones, string[] assets)
    {
        int[] array = new int[semitones.Length];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = i;
        }
        Array.Sort(array, (int a, int b) =>
        {
            int num = semitones[a].CompareTo(semitones[b]);
            if (num != 0)
            {
                return num;
            }
            int num2 = string.CompareOrdinal(assets[a], assets[b]);
            return (num2 == 0) ? a.CompareTo(b) : num2;
        });
        return array;
    }

    public static int VoiceStartMs(int index, int spacingMs)
    {
        return 1000 + index * spacingMs;
    }

    public static int EndCueStartMs(int voices, int spacingMs, int clipMs)
    {
        if (voices < 1)
        {
            return 1000;
        }
        return VoiceStartMs(voices - 1, spacingMs) + clipMs;
    }

    public static int ListenMs(int voices, int spacingMs, int clipMs, int endCueMs)
    {
        return EndCueStartMs(voices, spacingMs, clipMs) + endCueMs;
    }

    public static bool EndOpen(int materialCount, int playedCount, bool incomplete)
    {
        if (!incomplete)
        {
            return materialCount > playedCount;
        }
        return true;
    }

    public static bool WallMoved(double dx, double dy, double dz, double resetBlocks)
    {
        return dx * dx + dy * dy + dz * dz > resetBlocks * resetBlocks;
    }

    public static double ChorusPitch(double pitch, double rand01)
    {
        double num;
        if (rand01 < 0.0)
        {
            num = 0.0;
        }
        else
        {
            num = ((rand01 > 1.0) ? 1.0 : rand01);
        }
        return pitch * (0.99 + 0.02 * num);
    }
}
