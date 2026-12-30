using System;

namespace rfmechanics;

public static class OrcVoiceRules
{
    public const string BandKey = "rf-orc-band";

    public const string BiggestKey = "rf-orc-biggest";

    public const string VoicePitchKey = "voicepitch";

    public const int BiggestStep = 3;

    public const double MinVoicePitch = 0.3;

    public const double MaxVoicePitch = 2.0;

    public const double MinStepPitch = 0.5;

    public const double MaxStepPitch = 2.0;

    public const double MinStepVolume = 0.0;

    public const double MaxStepVolume = 2.0;

    public static int Step(int band, bool biggest)
    {
        if (biggest)
        {
            return 3;
        }
        if (band >= 0)
        {
            if (band <= 2)
            {
                return band;
            }
            return 2;
        }
        return 0;
    }

    public static double BasePitch(string voicePitch)
    {
        return voicePitch switch
        {
            "verylow" => 0.6, 
            "low" => 0.8, 
            "high" => 1.2, 
            "veryhigh" => 1.4, 
            _ => 1.0, 
        };
    }

    public static double VoicePitch(string voicePitch, bool applyOffset, double[] offsets, int step)
    {
        double num = BasePitch(voicePitch);
        if (!applyOffset)
        {
            return num;
        }
        return Clamp(num + Entry(offsets, step, 0.0), 0.3, 2.0);
    }

    public static bool NeedsWrite(double current, double desired)
    {
        if (!double.IsNaN(current))
        {
            return Math.Abs(current - desired) > 0.0001;
        }
        return true;
    }

    public static double StepPitch(double[] pitches, int step)
    {
        return Clamp(Entry(pitches, step, 1.0), 0.5, 2.0);
    }

    public static double StepVolume(double[] volumes, int step)
    {
        return Clamp(Entry(volumes, step, 1.0), 0.0, 2.0);
    }

    private static double Entry(double[] values, int step, double neutral)
    {
        if (values == null || values.Length == 0)
        {
            return neutral;
        }
        int num = ((step >= 0) ? ((step >= values.Length) ? (values.Length - 1) : step) : 0);
        double num2 = values[num];
        if (!double.IsNaN(num2) && !double.IsInfinity(num2))
        {
            return num2;
        }
        return neutral;
    }

    private static double Clamp(double value, double min, double max)
    {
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
}
