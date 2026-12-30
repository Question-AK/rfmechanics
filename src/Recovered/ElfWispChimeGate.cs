namespace rfmechanics;

public sealed class ElfWispChimeGate
{
    private double last = double.NegativeInfinity;

    public bool Open(double now, double cooldown)
    {
        if (double.IsNaN(now) || double.IsInfinity(now))
        {
            return false;
        }
        if (now >= last)
        {
            return !(now - last < ElfWispChimeRules.Cooldown(cooldown));
        }
        return true;
    }

    public bool TryTake(double now, double cooldown)
    {
        if (!Open(now, cooldown))
        {
            return false;
        }
        last = now;
        return true;
    }

    public void Reset()
    {
        last = double.NegativeInfinity;
    }
}
