using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace rfmechanics;

public static class DwarfTrailRules
{
    private static double Horizontal(TrailPoint p, double x, double z)
    {
        double num = p.X - x;
        double num2 = p.Z - z;
        return Math.Sqrt(num * num + num2 * num2);
    }

    private static bool Finite(double x, double y, double z)
    {
        if (!double.IsNaN(x) && !double.IsNaN(y) && !double.IsNaN(z) && !double.IsInfinity(x) && !double.IsInfinity(y))
        {
            return !double.IsInfinity(z);
        }
        return false;
    }

    public static bool ShouldRecord(List<TrailPoint> trail, double x, double y, double z, double spacing)
    {
        if (!Finite(x, y, z))
        {
            return false;
        }
        if (trail.Count == 0)
        {
            return true;
        }
        return Horizontal(trail[trail.Count - 1], x, z) >= spacing;
    }

    public static int LoopCutIndex(List<TrailPoint> trail, double x, double y, double z, double loopRadius)
    {
        if (!Finite(x, y, z))
        {
            return -1;
        }
        for (int i = 0; i + 3 < trail.Count; i++)
        {
            TrailPoint p = trail[i];
            if (Math.Abs(p.Y - y) <= 2.0 && Horizontal(p, x, z) <= loopRadius)
            {
                return i;
            }
        }
        return -1;
    }

    public static void Cut(List<TrailPoint> trail, int index)
    {
        if (index >= 0 && index < trail.Count)
        {
            trail.RemoveRange(index + 1, trail.Count - index - 1);
        }
    }

    public static void Thin(List<TrailPoint> trail)
    {
        if (trail.Count >= 3)
        {
            List<TrailPoint> list = new List<TrailPoint>();
            for (int i = 0; i < trail.Count; i += 2)
            {
                list.Add(trail[i]);
            }
            TrailPoint item = trail[trail.Count - 1];
            if ((trail.Count - 1) % 2 != 0)
            {
                list.Add(item);
            }
            trail.Clear();
            trail.AddRange(list);
        }
    }

    public static void Clear(List<TrailPoint> trail)
    {
        trail.Clear();
    }

    public static bool ShouldDiscardOnJoin(List<TrailPoint> trail, double x, double y, double z, double maxDistance)
    {
        if (trail.Count == 0)
        {
            return true;
        }
        return !(Horizontal(trail[trail.Count - 1], x, z) <= maxDistance);
    }

    public static List<int> ShowIndices(int count, int showPoints)
    {
        List<int> list = new List<int>();
        int num = count - 1;
        while (num >= 0 && list.Count < showPoints)
        {
            list.Add(num);
            num--;
        }
        return list;
    }

    public static string Serialize(List<TrailPoint> trail)
    {
        StringBuilder stringBuilder = new StringBuilder();
        foreach (TrailPoint item in trail)
        {
            stringBuilder.Append(item.X.ToString("R", CultureInfo.InvariantCulture)).Append(' ');
            stringBuilder.Append(item.Y.ToString("R", CultureInfo.InvariantCulture)).Append(' ');
            stringBuilder.Append(item.Z.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
        }
        return stringBuilder.ToString();
    }

    public static List<TrailPoint> Deserialize(string text)
    {
        List<TrailPoint> list = new List<TrailPoint>();
        if (text == null)
        {
            return list;
        }
        string[] array = text.Split('\n');
        for (int i = 0; i < array.Length; i++)
        {
            string[] array2 = array[i].Trim().Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (array2.Length == 3 && double.TryParse(array2[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && double.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && double.TryParse(array2[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3) && Finite(result, result2, result3))
            {
                list.Add(new TrailPoint(result, result2, result3));
            }
        }
        return list;
    }
}
