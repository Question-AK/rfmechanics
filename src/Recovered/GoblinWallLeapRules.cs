using System;

namespace rfmechanics;

public static class GoblinWallLeapRules
{
    public static bool OffCooldown(bool hasLast, long lastMs, long nowMs, double cooldownSeconds)
    {
        if (!hasLast)
        {
            return true;
        }
        return (double)(nowMs - lastMs) >= cooldownSeconds * 1000.0;
    }

    public static GoblinWallLeapSurface Classify(bool hasFace, int normalX, int normalY, int normalZ)
    {
        if (!hasFace)
        {
            return GoblinWallLeapSurface.None;
        }
        if (normalY != 0)
        {
            return GoblinWallLeapSurface.NotWall;
        }
        if (Math.Abs(normalX) + Math.Abs(normalZ) != 1)
        {
            return GoblinWallLeapSurface.NotWall;
        }
        return GoblinWallLeapSurface.Wall;
    }

    public static GoblinWallLeapRefusal Check(bool enabled, bool isGoblin, bool stanceActive, GoblinWallLeapSurface surface, bool alive, bool swimming, bool mounted, bool offCooldown)
    {
        if (!enabled)
        {
            return GoblinWallLeapRefusal.Disabled;
        }
        if (!isGoblin)
        {
            return GoblinWallLeapRefusal.NotGoblin;
        }
        if (!stanceActive)
        {
            return GoblinWallLeapRefusal.NoStance;
        }
        switch (surface)
        {
        case GoblinWallLeapSurface.None:
            return GoblinWallLeapRefusal.NoGrip;
        default:
            return GoblinWallLeapRefusal.NotWall;
        case GoblinWallLeapSurface.Wall:
            if (!alive)
            {
                return GoblinWallLeapRefusal.Dead;
            }
            if (swimming)
            {
                return GoblinWallLeapRefusal.Swimming;
            }
            if (mounted)
            {
                return GoblinWallLeapRefusal.Mounted;
            }
            if (!offCooldown)
            {
                return GoblinWallLeapRefusal.Cooldown;
            }
            return GoblinWallLeapRefusal.None;
        }
    }

    public static double ElevationFromPitch(double pitch)
    {
        return Math.PI - pitch;
    }

    public static void Impulse(double yaw, double elevation, double up, double forward, double pitchUpRange, double maxPitchDegrees, out double x, out double y, out double z)
    {
        double num = maxPitchDegrees * Math.PI / 180.0;
        double num2 = ((num > 0.0) ? Math.Max(-1.0, Math.Min(1.0, elevation / num)) : 0.0);
        y = up + pitchUpRange * num2;
        x = Math.Sin(yaw) * forward;
        z = Math.Cos(yaw) * forward;
    }
}
