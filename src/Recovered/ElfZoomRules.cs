namespace rfmechanics;

public static class ElfZoomRules
{
    public static double TransitionMs(bool zoomingIn, double inMs, double outMs)
    {
        if (!zoomingIn)
        {
            return outMs;
        }
        return inMs;
    }
}
