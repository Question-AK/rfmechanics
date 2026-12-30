using System;

namespace rfmechanics;

public static class ElfSongFlowRules
{
    public const double MinParticlesPerSecond = 3.0;

    public const double MaxParticlesPerSecond = 24.0;

    public const int MaxParticlesPerTick = 4;

    public const double MaxStepSeconds = 0.25;

    public const double TravelSeconds = 0.9;

    public const double DefaultHoldSeconds = 10.0;

    public const double ExpirySlackSeconds = 4.0;

    public const double HandForward = 0.4;

    public const double HandDrop = 0.45;

    public const int ActionNone = 0;

    public const int ActionTake = 1;

    public const int ActionMove = 2;

    public static bool ShouldSend(bool voiceEnabled, bool flowEnabled)
    {
        return voiceEnabled | flowEnabled;
    }

    public static int FlowAction(bool flowEnabled, ElfSongAction action)
    {
        if (!flowEnabled)
        {
            return 0;
        }
        switch (action)
        {
        case ElfSongAction.Take:
            return 1;
        case ElfSongAction.Move:
        case ElfSongAction.Nurture:
            return 2;
        default:
            return 0;
        }
    }

    public static bool IsFlowAction(int action)
    {
        if (action != 1)
        {
            return action == 2;
        }
        return true;
    }

    public static bool IsValidFace(int face)
    {
        if (face >= 0)
        {
            return face <= 5;
        }
        return false;
    }

    public static bool IsFullCube(bool allSidesSolid, int boxCount, double x1, double y1, double z1, double x2, double y2, double z2)
    {
        if (allSidesSolid && boxCount == 1 && x1 <= 0.001 && y1 <= 0.001 && z1 <= 0.001 && x2 >= 0.999 && y2 >= 0.999)
        {
            return z2 >= 0.999;
        }
        return false;
    }

    public static double EffectiveHold(double holdSeconds)
    {
        if (double.IsNaN(holdSeconds) || double.IsInfinity(holdSeconds) || holdSeconds <= 0.0)
        {
            return 10.0;
        }
        return holdSeconds;
    }

    public static double Progress(double elapsedSeconds, double holdSeconds)
    {
        if (double.IsNaN(elapsedSeconds) || elapsedSeconds <= 0.0)
        {
            return 0.0;
        }
        double num = elapsedSeconds / EffectiveHold(holdSeconds);
        if (!(num >= 1.0))
        {
            return num;
        }
        return 1.0;
    }

    public static bool Expired(double elapsedSeconds, double holdSeconds)
    {
        return elapsedSeconds > EffectiveHold(holdSeconds) + 4.0;
    }

    public static double ParticlesPerSecond(double progress)
    {
        if (double.IsNaN(progress))
        {
            progress = 0.0;
        }
        if (progress < 0.0)
        {
            progress = 0.0;
        }
        if (progress > 1.0)
        {
            progress = 1.0;
        }
        return 3.0 + 21.0 * progress;
    }

    public static double NextCarry(double carry, double progress, double stepSeconds)
    {
        if (double.IsNaN(stepSeconds) || stepSeconds < 0.0)
        {
            stepSeconds = 0.0;
        }
        if (stepSeconds > 0.25)
        {
            stepSeconds = 0.25;
        }
        return carry + ParticlesPerSecond(progress) * stepSeconds;
    }

    public static int WholeParticles(double carry)
    {
        if (double.IsNaN(carry) || carry < 1.0)
        {
            return 0;
        }
        double num = Math.Floor(carry);
        if (!(num > 4.0))
        {
            return (int)num;
        }
        return 4;
    }

    public static double LeftOver(double carry)
    {
        if (double.IsNaN(carry) || carry < 0.0)
        {
            return 0.0;
        }
        return carry - Math.Floor(carry);
    }

    public static double Lerp(double from, double to, double t)
    {
        return from + (to - from) * t;
    }

    public static double Velocity(double from, double to, double travelSeconds)
    {
        if (travelSeconds <= 0.0)
        {
            return 0.0;
        }
        return (to - from) / travelSeconds;
    }

    public static double HandX(double entityX, double yaw)
    {
        return entityX - Math.Sin(yaw) * 0.4;
    }

    public static double HandY(double entityY, double eyeHeight)
    {
        return entityY + eyeHeight - 0.45;
    }

    public static double HandZ(double entityZ, double yaw)
    {
        return entityZ - Math.Cos(yaw) * 0.4;
    }
}
