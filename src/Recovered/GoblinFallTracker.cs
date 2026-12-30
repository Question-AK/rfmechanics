using System;

namespace rfmechanics;

public sealed class GoblinFallTracker
{
    private bool sampled;

    private bool airborne;

    private double peakY;

    private double landedAt = double.NegativeInfinity;

    private double lastFall;

    public double LastFall => lastFall;

    public void Update(double y, bool onGround, bool braced, double now)
    {
        if (!sampled | braced)
        {
            sampled = true;
            airborne = false;
            peakY = y;
        }
        else if (onGround)
        {
            if (airborne)
            {
                lastFall = Math.Max(0.0, peakY - y);
                landedAt = now;
                airborne = false;
            }
            peakY = y;
        }
        else
        {
            airborne = true;
            peakY = Math.Max(peakY, y);
        }
    }

    public bool InWindow(double now, double minFallBlocks, double windowSeconds)
    {
        double num = now - landedAt;
        if (num >= 0.0 && num <= windowSeconds)
        {
            return lastFall >= minFallBlocks;
        }
        return false;
    }

    public bool InAir(double y, double minFallBlocks)
    {
        if (airborne)
        {
            return peakY - y >= minFallBlocks;
        }
        return false;
    }
}
