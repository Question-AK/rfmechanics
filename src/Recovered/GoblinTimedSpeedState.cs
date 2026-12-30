using System.Collections.Generic;

namespace rfmechanics;

public sealed class GoblinTimedSpeedState
{
    private readonly Dictionary<string, double> values = new Dictionary<string, double>();

    private readonly Dictionary<string, double> expiries = new Dictionary<string, double>();

    private double written;

    public double Written => written;

    public void Set(string name, double value, double nowSeconds, double durationSeconds)
    {
        if (!(value > 0.0) || !(durationSeconds > 0.0))
        {
            values.Remove(name);
            expiries.Remove(name);
        }
        else
        {
            values[name] = value;
            expiries[name] = nowSeconds + durationSeconds;
        }
    }

    public double Largest(double nowSeconds)
    {
        double num = 0.0;
        List<string> list = null;
        foreach (KeyValuePair<string, double> value in values)
        {
            if (expiries[value.Key] <= nowSeconds)
            {
                if (list == null)
                {
                    list = new List<string>();
                }
                list.Add(value.Key);
            }
            else if (value.Value > num)
            {
                num = value.Value;
            }
        }
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
            {
                values.Remove(list[i]);
                expiries.Remove(list[i]);
            }
        }
        return num;
    }

    public bool NextWrite(double nowSeconds, double threshold, out double value)
    {
        value = Largest(nowSeconds);
        if (value == 0.0)
        {
            if (written == 0.0)
            {
                return false;
            }
            written = 0.0;
            return true;
        }
        double num = value - written;
        if (num < 0.0)
        {
            num = 0.0 - num;
        }
        if (num <= threshold)
        {
            return false;
        }
        written = value;
        return true;
    }
}
