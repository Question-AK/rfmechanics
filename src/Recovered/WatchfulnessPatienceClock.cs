namespace rfmechanics;

public sealed class WatchfulnessPatienceClock
{
    private double seconds;

    private double anchorX;

    private double anchorY;

    private double anchorZ;

    private double lastHealth;

    private bool anchored;

    private bool haveHealth;

    public double Seconds => seconds;

    public void Reset()
    {
        seconds = 0.0;
        anchored = false;
        haveHealth = false;
    }

    public double Advance(double dt, double x, double y, double z, bool jumpedOrAirborne, double health, bool sprinting, bool walkingKeeps, double rate)
    {
        bool damaged = haveHealth && WatchfulnessPatienceRules.Damaged(lastHealth, health);
        haveHealth = !double.IsNaN(health) && !double.IsInfinity(health);
        if (haveHealth)
        {
            lastHealth = health;
        }
        bool moved = anchored && WatchfulnessPatienceRules.Moved(x - anchorX, y - anchorY, z - anchorZ);
        if (!anchored || WatchfulnessPatienceRules.ShouldReset(moved, jumpedOrAirborne, damaged, sprinting, walkingKeeps))
        {
            seconds = 0.0;
            anchorX = x;
            anchorY = y;
            anchorZ = z;
            anchored = true;
        }
        else if (dt > 0.0 && dt <= 0.5)
        {
            seconds += dt * ((double.IsNaN(rate) || double.IsInfinity(rate) || rate < 1.0) ? 1.0 : rate);
        }
        return seconds;
    }
}
