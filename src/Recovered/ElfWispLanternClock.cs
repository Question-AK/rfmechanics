namespace rfmechanics;

public sealed class ElfWispLanternClock
{
    public double MovedFor;

    public double StoppedFor;

    public double RollAcc;

    public bool Active;

    public void Reset()
    {
        MovedFor = (StoppedFor = (RollAcc = 0.0));
        Active = false;
    }

    public ElfWispLanternEvent Step(double speed, bool onGround, double dt, ElfWispJobSettings s)
    {
        if (double.IsNaN(dt) || double.IsInfinity(dt) || dt <= 0.0)
        {
            return ElfWispLanternEvent.None;
        }
        if (!onGround)
        {
            return ElfWispLanternEvent.None;
        }
        if (!double.IsNaN(speed) && speed >= s.WalkSpeed)
        {
            MovedFor += dt;
            StoppedFor = 0.0;
        }
        else
        {
            MovedFor = (RollAcc = 0.0);
            StoppedFor += dt;
        }
        if (Active)
        {
            if (StoppedFor < s.StopSeconds)
            {
                return ElfWispLanternEvent.None;
            }
            Active = false;
            return ElfWispLanternEvent.Release;
        }
        if (MovedFor < s.WalkSeconds)
        {
            return ElfWispLanternEvent.None;
        }
        RollAcc += dt;
        if (RollAcc < s.RollSeconds)
        {
            return ElfWispLanternEvent.None;
        }
        RollAcc -= s.RollSeconds;
        return ElfWispLanternEvent.Roll;
    }
}
