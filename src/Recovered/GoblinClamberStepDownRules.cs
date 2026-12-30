using System;

namespace rfmechanics;

public static class GoblinClamberStepDownRules
{
    public static bool ShouldRelax(bool sneak, bool stepDownEnabled, bool stanceEnabled, bool stanceActive, bool onGround, double motionY)
    {
        if ((sneak & stepDownEnabled & stanceEnabled & stanceActive & onGround) && !double.IsNaN(motionY))
        {
            return motionY <= 0.0;
        }
        return false;
    }

    public static int MinDrop(int configured)
    {
        return Math.Min(8, Math.Max(2, configured));
    }

    public static bool DropAtLeast(int minDrop, Func<int, bool> collidesAtDepth)
    {
        int num = MinDrop(minDrop);
        for (int i = 1; i < num; i++)
        {
            if (collidesAtDepth(i))
            {
                return false;
            }
        }
        return true;
    }
}
