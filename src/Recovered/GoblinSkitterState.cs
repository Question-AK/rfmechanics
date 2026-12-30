namespace rfmechanics;

public sealed class GoblinSkitterState
{
    private bool hasBurst;

    private double lastBurstSeconds;

    public bool TryBurst(double nowSeconds, double cooldownSeconds)
    {
        if (hasBurst && nowSeconds - lastBurstSeconds < cooldownSeconds)
        {
            return false;
        }
        hasBurst = true;
        lastBurstSeconds = nowSeconds;
        return true;
    }
}
