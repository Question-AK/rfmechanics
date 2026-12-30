using System;

namespace rfmechanics;

public sealed class ElfSongPlaceGuardState
{
    public const double DefaultDelaySeconds = 0.5;

    public const double MaxDelaySeconds = 3.0;

    private bool armed;

    private long releasedMs = -1L;

    public bool Armed => armed;

    public static double ClampDelay(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds))
        {
            return 0.5;
        }
        return Math.Max(0.0, Math.Min(3.0, seconds));
    }

    public void Arm()
    {
        armed = true;
        releasedMs = -1L;
    }

    public void Disarm()
    {
        armed = false;
        releasedMs = -1L;
    }

    public void Observe(bool rightDown, long nowMs, double delaySeconds)
    {
        if (armed)
        {
            if (rightDown)
            {
                releasedMs = -1L;
            }
            else if (releasedMs < 0)
            {
                releasedMs = nowMs;
            }
            else if ((double)(nowMs - releasedMs) >= ClampDelay(delaySeconds) * 1000.0)
            {
                Disarm();
            }
        }
    }

    public bool Blocks(long nowMs, double delaySeconds)
    {
        if (!armed)
        {
            return false;
        }
        if (releasedMs >= 0 && (double)(nowMs - releasedMs) >= ClampDelay(delaySeconds) * 1000.0)
        {
            Disarm();
            return false;
        }
        releasedMs = -1L;
        return true;
    }
}
