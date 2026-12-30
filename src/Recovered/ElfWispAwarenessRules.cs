using System;

namespace rfmechanics;

public static class ElfWispAwarenessRules
{
    public const double DefaultLag = 0.15;

    public const double ArriveDistance = 0.5;

    public const double HoldRate = 0.5;

    public const double MaxApproachSpeed = 1.5;

    public const double MinHoverHeight = 1.5;

    public const double MaxHoverHeight = 3.0;

    public const double MinHoverSeconds = 15.0;

    public const double MaxHoverSeconds = 30.0;

    public const double MinLoopSeconds = 1.0;

    public const double MaxLoopSeconds = 1.5;

    public const double MinLoopSize = 0.8;

    public const double MaxLoopSize = 1.2;

    public const double MinAckSeconds = 0.4;

    public const double MaxAckSeconds = 0.6;

    public const double MinAckDip = 0.3;

    public const double MaxAckDip = 0.5;

    public const double MaxAckBrighten = 1.0;

    public const double MaxApproachSeconds = 20.0;

    public const double LeaveSpeed = 0.4;

    public const double LeaveRise = 0.15;

    public const double MaxPulseAmount = 0.3;

    public const double MinPulseHz = 0.1;

    public const double MaxPulseHz = 2.0;

    public const double PulseLag = 0.3;

    private static bool Finite(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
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

    private static double Within(double value, double min, double max, double fallback)
    {
        if (!Finite(value))
        {
            return fallback;
        }
        return Clamp(value, min, max);
    }

    public static double Lag(double lag)
    {
        return Within(lag, 0.01, 2.0, 0.15);
    }

    public static double Follow(double current, double target, double dt, double lag)
    {
        if (!Finite(target))
        {
            return current;
        }
        if (!Finite(current))
        {
            return target;
        }
        if (!Finite(dt) || dt <= 0.0)
        {
            return current;
        }
        return current + (target - current) * (1.0 - Math.Exp((0.0 - dt) / Lag(lag)));
    }

    public static double CentreY(double feetY, double boxY1, double boxY2)
    {
        return feetY + (boxY1 + boxY2) * 0.5;
    }

    public static double TopY(double feetY, double boxY2)
    {
        return feetY + (Finite(boxY2) ? Math.Max(0.0, boxY2) : 1.0);
    }

    public static double ApproachSpeed(double speed)
    {
        return Within(speed, 0.1, 1.5, 1.5);
    }

    public static double HoverHeight(double height)
    {
        return Within(height, 1.5, 3.0, 2.0);
    }

    public static double LoopSeconds(double seconds)
    {
        return Within(seconds, 1.0, 1.5, 1.2);
    }

    public static double LoopSize(double size)
    {
        return Within(size, 0.8, 1.2, 1.0);
    }

    public static double AckSeconds(double seconds)
    {
        return Within(seconds, 0.4, 0.6, 0.5);
    }

    public static double AckDip(double dip)
    {
        return Within(dip, 0.3, 0.5, 0.4);
    }

    public static double AckBrighten(double amount)
    {
        return Within(amount, 0.0, 1.0, 0.6);
    }

    public static double PulseAmount(double amount)
    {
        return Within(amount, 0.0, 0.3, 0.12);
    }

    public static double PulseHz(double hz)
    {
        return Within(hz, 0.1, 2.0, 0.6);
    }

    public static double PulseTarget(ElfWispAwarenessStage stage, bool valid, bool spotted)
    {
        return (valid && !spotted && (stage == ElfWispAwarenessStage.Loop || stage == ElfWispAwarenessStage.Hover)) ? 1 : 0;
    }

    public static double PulseScale(double amount, double hz, double seconds, double weight)
    {
        double num = (Finite(seconds) ? seconds : 0.0);
        return 1.0 + Within(weight, 0.0, 1.0, 0.0) * PulseAmount(amount) * Math.Sin(Math.PI * 2.0 * PulseHz(hz) * num);
    }

    public static double HoverSeconds(double min, double max, double rand01)
    {
        double num = Within(min, 15.0, 30.0, 15.0);
        double num2 = Within(max, num, 30.0, 30.0);
        return num + (num2 - num) * Within(rand01, 0.0, 1.0, 0.5);
    }

    public static double StepShare(double distance, double speed, double dt)
    {
        if (!Finite(distance) || distance <= 1E-06 || !Finite(dt) || dt <= 0.0 || !Finite(speed) || speed <= 0.0)
        {
            return 0.0;
        }
        return Math.Min(1.0, speed * dt / distance);
    }

    public static void LoopOffset(double t01, double size, double yaw, out double dx, out double dy, out double dz)
    {
        double num = Within(t01, 0.0, 1.0, 1.0);
        double num2 = num * num * (3.0 - 2.0 * num);
        double num3 = Math.PI * 2.0 * num2;
        double num4 = LoopSize(size) * 0.5;
        double num5 = num4 * Math.Sin(num3);
        dx = Math.Sin(yaw) * num5;
        dy = num4 * (1.0 - Math.Cos(num3));
        dz = Math.Cos(yaw) * num5;
    }

    public static double AckWave(double t01)
    {
        if (!Finite(t01) || !(t01 > 0.0) || !(t01 < 1.0))
        {
            return 0.0;
        }
        return Math.Sin(Math.PI * t01);
    }

    public static double AckGlow(double t01, double brighten)
    {
        return 1.0 + AckBrighten(brighten) * AckWave(t01);
    }

    public static double AckDipOffset(double t01, double dip)
    {
        return (0.0 - AckDip(dip)) * AckWave(t01);
    }

    public static bool ChimeAllowed(bool spotted, double quietUntil, double now)
    {
        if (!spotted)
        {
            return !(now < quietUntil);
        }
        return false;
    }

    public static double QuietUntil(double now, double loopSeconds, double hoverSeconds)
    {
        return now + LoopSeconds(loopSeconds) + Math.Max(0.0, Finite(hoverSeconds) ? hoverSeconds : 0.0);
    }

    public static ElfWispAwarenessStage Next(ElfWispAwarenessStage stage, bool valid, bool spotted, bool visible, double distance, double stageAge, double loopSeconds, double hoverSeconds, double ackSeconds)
    {
        switch (stage)
        {
        case ElfWispAwarenessStage.Leave:
            return stage;
        case ElfWispAwarenessStage.Ack:
            if (!(stageAge >= AckSeconds(ackSeconds)))
            {
                return stage;
            }
            return ElfWispAwarenessStage.Leave;
        default:
            if (!valid)
            {
                return ElfWispAwarenessStage.Leave;
            }
            switch (stage)
            {
            case ElfWispAwarenessStage.Approach:
                if (spotted || stageAge >= 20.0)
                {
                    return ElfWispAwarenessStage.Leave;
                }
                if (!(distance <= 0.5))
                {
                    return stage;
                }
                if (!visible)
                {
                    return ElfWispAwarenessStage.Leave;
                }
                return ElfWispAwarenessStage.Loop;
            case ElfWispAwarenessStage.Loop:
                if (!(stageAge < LoopSeconds(loopSeconds)))
                {
                    if (!spotted)
                    {
                        return ElfWispAwarenessStage.Hover;
                    }
                    return ElfWispAwarenessStage.Ack;
                }
                return stage;
            default:
                if (spotted)
                {
                    return ElfWispAwarenessStage.Ack;
                }
                if (!(stageAge >= hoverSeconds))
                {
                    return stage;
                }
                return ElfWispAwarenessStage.Leave;
            }
        }
    }

    public static bool CanTake(bool fading, bool summoned, bool called, double distance, double reach)
    {
        if (!fading && !summoned && !called && Finite(distance))
        {
            return distance <= reach;
        }
        return false;
    }

    public static double EdgeYaw(double viewYaw, double targetYaw, double halfAngle)
    {
        double num = Math.IEEERemainder(targetYaw - viewYaw, Math.PI * 2.0);
        return viewYaw + ((num < 0.0) ? (0.0 - halfAngle) : halfAngle);
    }

    public static double HoldAge(double held, double dt, double fadeIn, double fadeOut)
    {
        double num = (Finite(held) ? Clamp(held, 0.0, 1.0) : 0.0);
        double num2 = Clamp(fadeIn, 0.0, 1.0);
        double max = Math.Max(num2, 1.0 - Clamp(fadeOut, 0.0, 1.0));
        double num3 = Clamp(num, num2, max);
        double num4 = ((Finite(dt) && dt > 0.0) ? (dt * 0.5) : 0.0);
        if (!(num < num3))
        {
            return Math.Max(num3, num - num4);
        }
        return Math.Min(num3, num + num4);
    }

    public static double LifeFor(double age, double life, double fade)
    {
        double num = 52.1 + Math.Max(0.0, Finite(fade) ? fade : 0.0);
        double num2 = Math.Max(0.0, Finite(age) ? age : 0.0) + 2.0 * num + 2.0;
        if (!Finite(life))
        {
            return num2;
        }
        return Math.Max(life, num2);
    }
}
