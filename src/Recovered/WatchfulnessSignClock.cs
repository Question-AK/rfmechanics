using System;

namespace rfmechanics;

public sealed class WatchfulnessSignClock
{
    private double level;

    private bool exhaled;

    public double Level => level;

    public void Stop()
    {
        level = 0.0;
        exhaled = false;
    }

    public bool Advance(double dt, double ramp, double fadeSeconds)
    {
        double num;
        if (double.IsNaN(ramp) || double.IsInfinity(ramp))
        {
            num = 0.0;
        }
        else if (ramp < 0.0)
        {
            num = 0.0;
        }
        else
        {
            num = ((ramp > 1.0) ? 1.0 : ramp);
        }
        double num2 = ((double.IsNaN(dt) || double.IsInfinity(dt) || dt < 0.0) ? 0.0 : dt);
        if (num >= level)
        {
            level = num;
        }
        else
        {
            level = Math.Max(num, level - num2 / WatchfulnessSignRules.FadeSeconds(fadeSeconds));
        }
        if (num < 1.0)
        {
            exhaled = false;
            return false;
        }
        if (exhaled)
        {
            return false;
        }
        exhaled = true;
        return true;
    }
}
