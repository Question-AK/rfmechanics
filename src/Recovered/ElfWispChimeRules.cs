using System;
using System.Collections.Generic;
using System.Globalization;

namespace rfmechanics;

public static class ElfWispChimeRules
{
    public const double DefaultCooldown = 4.0;

    public const double MinCooldown = 0.1;

    public const double MaxCooldown = 30.0;

    public const double DefaultNoteGap = 0.24;

    public const double MinNoteGap = 0.1;

    public const double MaxNoteGap = 1.0;

    public const int MinNotes = 1;

    public const int MaxNotes = 4;

    public const int StartSpreadSteps = 1;

    public const string DefaultSound = "game:sounds/voice/altoflute";

    public const double NoteTaper = 0.8;

    public const double MaxGapSpread = 0.9;

    public const double MaxVolumeSpread = 0.6;

    public const double TailSeconds = 1.0;

    private const int SeedSearch = 512;

    private static bool Finite(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
    }

    public static double Cooldown(double seconds)
    {
        if (!Finite(seconds))
        {
            return 4.0;
        }
        return Math.Max(0.1, Math.Min(30.0, seconds));
    }

    public static double NoteGapSeconds(double seconds)
    {
        if (!Finite(seconds))
        {
            return 0.24;
        }
        return Math.Max(0.1, Math.Min(1.0, seconds));
    }

    public static int NoteCount(int notes)
    {
        return Math.Max(1, Math.Min(4, notes));
    }

    public static int SnapToScale(int semitones)
    {
        int[] array = ElfSongVoiceRules.Scale();
        int num = array[0];
        for (int i = 1; i < array.Length; i++)
        {
            if (Math.Abs(array[i] - semitones) < Math.Abs(num - semitones))
            {
                num = array[i];
            }
        }
        return num;
    }

    public static int Note(ElfSeason season, ElfWispChimeSettings settings)
    {
        return SnapToScale(ElfSeasonRules.Semitones(season, settings.SpringSemitones, settings.SummerSemitones, settings.AutumnSemitones, settings.WinterSemitones));
    }

    public static double Unit(int seed, int slot)
    {
        int num = seed * -1640531535 + (slot + 1) * 40503;
        int num2 = (num ^ (num >>> 15)) * -2048144777;
        int num3 = (num2 ^ (num2 >>> 13)) * -1028477379;
        return (double)((uint)(num3 ^ (num3 >>> 16)) >> 8) / 16777216.0;
    }

    public static int PhraseCount(ElfWispChimeSettings settings, int seed)
    {
        int num = NoteCount(settings.NotesMin);
        int num2 = Math.Max(num, NoteCount(settings.Notes));
        return Math.Min(num2, num + (int)(Unit(seed, 0) * (double)(num2 - num + 1)));
    }

    public static int StartNote(ElfSeason season, ElfWispChimeSettings settings, int seed)
    {
        int[] array = ElfSongVoiceRules.Scale();
        int num = Array.IndexOf(array, Note(season, settings));
        int num2 = (int)(Unit(seed, 30) * 3.0) - 1;
        return array[Math.Max(0, Math.Min(array.Length - 1, num + num2))];
    }

    public static int PickSound(int count, int last, double rand01)
    {
        if (count <= 1)
        {
            return 0;
        }
        double num = (Finite(rand01) ? Math.Max(0.0, Math.Min(0.999999, rand01)) : 0.0);
        if (last < 0 || last >= count)
        {
            return (int)(num * (double)count);
        }
        int num2 = (int)(num * (double)(count - 1));
        if (num2 < last)
        {
            return num2;
        }
        return num2 + 1;
    }

    public static int PhraseSeed(ElfSeason season, ElfWispChimeSettings settings, int seed)
    {
        return SeedOpeningOn(Note(season, settings), seed);
    }

    private static int SeedOpeningOn(int register, int seed)
    {
        for (int i = 0; i < 512; i++)
        {
            int num = seed + i;
            if (ElfSongVoiceRules.NoteSemitones(num, 0) == register)
            {
                return num;
            }
        }
        return seed;
    }

    public static int[] Phrase(ElfSeason season, ElfWispChimeSettings settings, int seed)
    {
        int seed2 = SeedOpeningOn(StartNote(season, settings, seed), seed);
        int[] array = new int[PhraseCount(settings, seed)];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = ElfSongVoiceRules.NoteSemitones(seed2, i);
        }
        return array;
    }

    private static double Spread(double value, double max)
    {
        if (!Finite(value))
        {
            return 0.0;
        }
        return Math.Max(0.0, Math.Min(max, value));
    }

    public static double NoteDelay(int index, ElfWispChimeSettings settings, int seed)
    {
        double num = NoteGapSeconds(settings.NoteGap);
        double num2 = Spread(settings.GapSpread, 0.9);
        double num3 = 0.0;
        for (int i = 1; i <= index; i++)
        {
            num3 += Math.Max(0.1, Math.Min(1.0, num * (1.0 + num2 * (2.0 * Unit(seed, 10 + i) - 1.0))));
        }
        return num3;
    }

    public static double PhraseSeconds(ElfWispChimeSettings settings, int seed)
    {
        return NoteDelay(PhraseCount(settings, seed) - 1, settings, seed) + 1.0;
    }

    public static double VolumeFactor(ElfWispChimeSettings settings, int seed, int index)
    {
        return 1.0 - Spread(settings.VolumeSpread, 0.6) * Unit(seed, 20 + index);
    }

    public static double NoteVolume(ElfSeason season, ElfWispChimeSettings settings, double baseVolume, int index)
    {
        double num = ElfSeasonRules.HoldFactor(season, settings.VolumeSpring, settings.VolumeSummer, settings.VolumeAutumn, settings.VolumeWinter);
        return Clamp01(baseVolume * num) * Math.Pow(0.8, index);
    }

    public static double Clamp01(double value)
    {
        if (!Finite(value))
        {
            return 0.0;
        }
        return Math.Max(0.0, Math.Min(1.0, value));
    }

    public static double Pitch(int semitones)
    {
        return ElfSongVoiceRules.NotePitch(1.0, semitones, 0);
    }

    public static bool HasPosition(double x, double y, double z)
    {
        if (Finite(x) && Finite(y) && Finite(z))
        {
            if (x == 0.0 && y == 0.0)
            {
                return z != 0.0;
            }
            return true;
        }
        return false;
    }

    public static string EffectiveSound(string session, string file)
    {
        if (!string.IsNullOrWhiteSpace(session))
        {
            return session.Trim();
        }
        if (!string.IsNullOrWhiteSpace(file))
        {
            return file.Trim();
        }
        return "game:sounds/voice/altoflute";
    }

    public static string[] EffectivePool(string session, string[] file)
    {
        if (!string.IsNullOrWhiteSpace(session))
        {
            return new string[1] { session.Trim() };
        }
        List<string> list = new List<string>();
        if (file != null)
        {
            foreach (string text in file)
            {
                if (!string.IsNullOrWhiteSpace(text))
                {
                    list.Add(text.Trim());
                }
            }
        }
        if (list.Count <= 0)
        {
            return new string[1] { "game:sounds/voice/altoflute" };
        }
        return list.ToArray();
    }

    public static double EffectiveVolume(double? session, double file)
    {
        return Clamp01(session.HasValue ? session.Value : file);
    }

    public static bool IsIndex(string text)
    {
        int result;
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
    }

    public static int CandidateIndex(string text, int count)
    {
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            return -1;
        }
        if (result < 1 || result > count)
        {
            return -1;
        }
        return result - 1;
    }

    public static bool TryVolume(string text, out double volume)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out volume))
        {
            return Finite(volume);
        }
        return false;
    }
}
