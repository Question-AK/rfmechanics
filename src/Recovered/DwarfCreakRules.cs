namespace rfmechanics;

public static class DwarfCreakRules
{
    public static double Volume(double instability, double minInstability, double maxVolume)
    {
        if (!(instability > minInstability))
        {
            return 0.0;
        }
        if (minInstability >= 1.0 || instability >= 1.0)
        {
            return maxVolume;
        }
        return maxVolume * (instability - minInstability) / (1.0 - minInstability);
    }

    public static double FadeStep(double current, double target, double elapsedMs, double fadeMs)
    {
        if (!(fadeMs > 0.0))
        {
            return target;
        }
        if (!(elapsedMs > 0.0))
        {
            return current;
        }
        double num = elapsedMs / fadeMs;
        if (target > current)
        {
            if (!(current + num >= target))
            {
                return current + num;
            }
            return target;
        }
        if (!(current - num <= target))
        {
            return current - num;
        }
        return target;
    }

    public static int Best(double[] instabilities)
    {
        int num = -1;
        if (instabilities == null)
        {
            return num;
        }
        for (int i = 0; i < instabilities.Length; i++)
        {
            double num2 = instabilities[i];
            if (!double.IsNaN(num2) && (num < 0 || num2 > instabilities[num]))
            {
                num = i;
            }
        }
        return num;
    }

    public static bool CacheValid(double age, double cacheSeconds)
    {
        if (age >= 0.0)
        {
            return age < cacheSeconds;
        }
        return false;
    }

    public static bool MayCreak(double stillSeconds, double requiredStill, bool stanceHeld)
    {
        if (stanceHeld)
        {
            return true;
        }
        if (requiredStill <= 0.0)
        {
            return true;
        }
        return stillSeconds >= requiredStill;
    }
}
