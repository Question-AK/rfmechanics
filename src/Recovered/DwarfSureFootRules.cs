using System;

namespace rfmechanics;

public static class DwarfSureFootRules
{
    public static bool ShouldClamp(bool sneak, bool enabled, bool braced, bool onGround, double motionY)
    {
        if ((!sneak & enabled & braced & onGround) && !double.IsNaN(motionY))
        {
            return motionY <= 0.0;
        }
        return false;
    }

    public static int MinDrop(int configured)
    {
        return Math.Min(8, Math.Max(1, configured));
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
