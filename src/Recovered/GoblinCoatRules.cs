using System;
using System.Globalization;

namespace rfmechanics;

public static class GoblinCoatRules
{
    public const double HandForward = 0.4;

    public const double HandSide = 0.3;

    public const double HandDrop = 0.6;

    public const int CoatFlyCount = 3;

    public const int FesterFlyCount = 5;

    public static int Cap(int coatHits)
    {
        if (coatHits >= 1)
        {
            return coatHits;
        }
        return 1;
    }

    public static bool NeedsCoat(int hitsLeft, int coatHits)
    {
        return hitsLeft < Cap(coatHits);
    }

    public static int Apply(int coatHits)
    {
        return Cap(coatHits);
    }

    public static int Consume(int hitsLeft)
    {
        if (hitsLeft <= 0)
        {
            return 0;
        }
        return hitsLeft - 1;
    }

    public static bool IsEmpty(int hitsLeft)
    {
        return hitsLeft <= 0;
    }

    public static int DripCount(double ratePerSecond, double dtSeconds, double roll)
    {
        if (!(ratePerSecond > 0.0) || !(dtSeconds > 0.0))
        {
            return 0;
        }
        double num = ratePerSecond * dtSeconds;
        int num2 = (int)num;
        return num2 + ((roll < num - (double)num2) ? 1 : 0);
    }

    public static double PlayerYaw(double bodyYaw)
    {
        return bodyYaw + Math.PI;
    }

    public static double HandX(double entityX, double yaw)
    {
        return entityX - Math.Sin(yaw) * 0.4 + Math.Cos(yaw) * 0.3;
    }

    public static double HandY(double entityY, double eyeHeight)
    {
        return entityY + eyeHeight - 0.6;
    }

    public static double HandZ(double entityZ, double yaw)
    {
        return entityZ - Math.Cos(yaw) * 0.4 - Math.Sin(yaw) * 0.3;
    }

    public static bool InView(double forward, double side, double drop, double halfFovDegrees)
    {
        if (!(forward > 0.0))
        {
            return false;
        }
        double num = Math.Tan(halfFovDegrees * Math.PI / 180.0);
        if (Math.Abs(drop) / forward < num)
        {
            return Math.Abs(side) / forward < num;
        }
        return false;
    }

    public static double FlySize(int charges, int cap, double min, double max)
    {
        if (cap <= 1 || charges >= cap)
        {
            return max;
        }
        if (charges <= 1)
        {
            return min;
        }
        return min + (max - min) * (double)(charges - 1) / (double)(cap - 1);
    }

    public static int ParseArgb(string text, int fallback)
    {
        if (text == null)
        {
            return fallback;
        }
        string text2 = text.Trim();
        if (text2.Length == 0)
        {
            return fallback;
        }
        if (text2[0] == '#')
        {
            if (!uint.TryParse(text2.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result))
            {
                return fallback;
            }
            if (text2.Length == 7)
            {
                return -16777216 | (int)result;
            }
            if (text2.Length == 9)
            {
                return (int)result;
            }
            return fallback;
        }
        if (!long.TryParse(text2, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
        {
            return fallback;
        }
        if (result2 < int.MinValue || result2 > uint.MaxValue)
        {
            return fallback;
        }
        return (int)(result2 & 0xFFFFFFFFu);
    }

    public static int Channel(int argb, int shift)
    {
        return (argb >> shift) & 0xFF;
    }
}
