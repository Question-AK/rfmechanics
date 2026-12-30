using System;

namespace rfmechanics;

public static class ElfSongVoiceRules
{
    public const int FalterSemitones = -5;

    public const double FalterVolumeFactor = 0.5;

    public const string FallbackVoice = "altoflute";

    public const double DefaultNoteSeconds = 0.8;

    public const double MinNoteSeconds = 0.3;

    public const double MaxNoteSeconds = 3.0;

    public const double MinPitch = 0.25;

    public const double MaxPitch = 2.0;

    private static readonly int[] LullabyScale = new int[7] { -7, -5, -2, 0, 3, 5, 7 };

    public static double PitchMultiplier(int semitones)
    {
        return Math.Pow(2.0, (double)semitones / 12.0);
    }

    public static bool InRange(double dx, double dy, double dz, double range)
    {
        if (double.IsNaN(range) || double.IsInfinity(range) || range <= 0.0)
        {
            return false;
        }
        return dx * dx + dy * dy + dz * dz <= range * range;
    }

    public static int[] Hearers(double singerX, double singerY, double singerZ, double[] x, double[] y, double[] z, double range)
    {
        int[] array = new int[x.Length];
        int num = 0;
        for (int i = 0; i < x.Length; i++)
        {
            if (InRange(x[i] - singerX, y[i] - singerY, z[i] - singerZ, range))
            {
                array[num++] = i;
            }
        }
        int[] array2 = new int[num];
        Array.Copy(array, array2, num);
        return array2;
    }

    public static bool InChoir(double otherSingerDistance, double choirRange)
    {
        if (double.IsNaN(otherSingerDistance) || otherSingerDistance < 0.0)
        {
            return false;
        }
        if (double.IsNaN(choirRange) || double.IsInfinity(choirRange))
        {
            return false;
        }
        return otherSingerDistance <= choirRange;
    }

    public static int VoiceSemitones(int seasonSemitones, bool inChoir, int harmonySemitones)
    {
        if (!inChoir)
        {
            return seasonSemitones;
        }
        return seasonSemitones + harmonySemitones;
    }

    public static double ChoirHoldFactor(bool inChoir, double factor)
    {
        if (!inChoir)
        {
            return 1.0;
        }
        if (double.IsNaN(factor) || double.IsInfinity(factor) || factor <= 0.0)
        {
            return 1.0;
        }
        return factor;
    }

    public static int[] Scale()
    {
        return (int[])LullabyScale.Clone();
    }

    public static bool IsVoiceCode(string voiceType)
    {
        if (string.IsNullOrWhiteSpace(voiceType))
        {
            return false;
        }
        string text = voiceType.Trim();
        foreach (char c in text)
        {
            if ((c < 'a' || c > 'z') && (c < 'A' || c > 'Z') && (c < '0' || c > '9') && c != '_' && c != '-')
            {
                return false;
            }
        }
        return true;
    }

    public static string VoiceCode(bool usePlayerVoice, string voiceType)
    {
        if (!usePlayerVoice || !IsVoiceCode(voiceType))
        {
            return "altoflute";
        }
        return voiceType.Trim().ToLowerInvariant();
    }

    public static double VoicePitch(bool usePlayerVoice, string voiceType, string voicePitch)
    {
        if (!usePlayerVoice || !IsVoiceCode(voiceType) || voicePitch == null)
        {
            return 1.0;
        }
        return voicePitch.Trim().ToLowerInvariant() switch
        {
            "verylow" => 0.6, 
            "low" => 0.8, 
            "high" => 1.2, 
            "veryhigh" => 1.4, 
            _ => 1.0, 
        };
    }

    public static double ClampNoteSeconds(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0.0)
        {
            return 0.8;
        }
        return Math.Max(0.3, Math.Min(3.0, seconds));
    }

    public static double NoteAttackSeconds(double noteSeconds)
    {
        return Math.Min(0.15, noteSeconds * 0.25);
    }

    public static double NoteFadeSeconds(double noteSeconds)
    {
        return noteSeconds * 1.5;
    }

    private static uint Advance(uint state)
    {
        return state * 1664525 + 1013904223;
    }

    private static int Roll(uint state)
    {
        return (int)((state >> 16) % 100);
    }

    public static int NoteSemitones(int seed, int index)
    {
        uint num = Advance((uint)seed);
        int num2 = (int)((num >> 16) % (uint)LullabyScale.Length);
        for (int i = 0; i < index; i++)
        {
            num = Advance(num);
            int num3 = Roll(num);
            int num4 = ((num3 < 40) ? 1 : ((num3 < 80) ? (-1) : ((num3 < 90) ? 2 : (-2))));
            int num5 = num2 + num4;
            if (num5 < 0 || num5 >= LullabyScale.Length)
            {
                num5 = num2 - num4;
            }
            num2 = num5;
        }
        return LullabyScale[num2];
    }

    public static double NotePitch(double voicePitch, int semitones, int scaleSemitones)
    {
        double num = voicePitch * PitchMultiplier(semitones + scaleSemitones);
        if (double.IsNaN(num) || double.IsInfinity(num) || num <= 0.0)
        {
            return 1.0;
        }
        while (num > 2.0)
        {
            num /= 2.0;
        }
        while (num < 0.25)
        {
            num *= 2.0;
        }
        return num;
    }
}
