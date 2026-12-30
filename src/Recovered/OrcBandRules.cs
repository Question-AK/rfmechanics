namespace rfmechanics;

public static class OrcBandRules
{
    public const int Lean = 0;

    public const int Standard = 1;

    public const int Bulky = 2;

    public static long FadeMs(double hours)
    {
        if (!(hours > 0.0))
        {
            return 0L;
        }
        return (long)(hours * 3600000.0);
    }

    public static bool WindowOpen(OrcBandInput i)
    {
        if (i.RendAt > 0)
        {
            return i.OnlineMs < i.FadeMs;
        }
        return false;
    }

    public static long AdvanceOnline(long onlineMs, long rendAt, long seenRendAt, long elapsedMs, out long newSeen)
    {
        long num = ((onlineMs > 0) ? onlineMs : 0);
        if (rendAt > seenRendAt)
        {
            newSeen = rendAt;
            return 0L;
        }
        newSeen = seenRendAt;
        if (elapsedMs <= 0)
        {
            return num;
        }
        return num + elapsedMs;
    }

    public static int Step(OrcBandInput i, int current)
    {
        switch (current)
        {
        case 0:
            return (i.Protein >= i.UpLeanToStandard) ? 1 : 0;
        case 1:
            if (i.Protein < i.DownLeanToStandard)
            {
                return 0;
            }
            if (i.Protein >= i.UpStandardToBulky && WindowOpen(i))
            {
                return 2;
            }
            return 1;
        case 2:
            if (i.Protein < i.DownStandardToBulky)
            {
                return 1;
            }
            if (i.OnlineMs >= i.FadeMs)
            {
                return 1;
            }
            return 2;
        default:
            return 0;
        }
    }

    public static int Resolve(OrcBandInput i, int current)
    {
        for (int j = 0; j < 2; j++)
        {
            int num = Step(i, current);
            if (num == current)
            {
                return current;
            }
            current = num;
        }
        return current;
    }

    public static int OnLoad(OrcBandInput i, int stored)
    {
        if (stored == 2 && i.OnlineMs < i.FadeMs && i.Protein >= i.DownStandardToBulky)
        {
            return 2;
        }
        if (i.Protein >= i.UpStandardToBulky && WindowOpen(i))
        {
            return 2;
        }
        if (i.Protein >= i.UpLeanToStandard)
        {
            return 1;
        }
        return 0;
    }

    public static bool NearDrop(OrcBandInput i, int band, long warnMs, double margin)
    {
        if (band == 2 && i.FadeMs > 0 && i.FadeMs - i.OnlineMs <= warnMs)
        {
            return true;
        }
        double num;
        switch (band)
        {
        case 0:
            return false;
        default:
            num = i.DownLeanToStandard;
            break;
        case 2:
            num = i.DownStandardToBulky;
            break;
        }
        double num2 = num;
        if (i.Protein >= num2)
        {
            return i.Protein - num2 <= margin;
        }
        return false;
    }

    public static bool GrowlDue(OrcBandInput i, int band, long warnMs, double margin, long nowMs, long lastGrowlMs, long cooldownMs)
    {
        if (lastGrowlMs > 0 && nowMs >= lastGrowlMs && nowMs - lastGrowlMs < cooldownMs)
        {
            return false;
        }
        return NearDrop(i, band, warnMs, margin);
    }

    public static long CounterForFade(long fadeMs, double minutesLeft)
    {
        long num = ((minutesLeft > 0.0) ? ((long)(minutesLeft * 60000.0)) : 0);
        if (num > fadeMs)
        {
            num = fadeMs;
        }
        return fadeMs - num;
    }
}
