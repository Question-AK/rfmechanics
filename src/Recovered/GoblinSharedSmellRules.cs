using System.Collections.Generic;

namespace rfmechanics;

public static class GoblinSharedSmellRules
{
    public static float EffectiveLevel(bool enabled, float ownLevel, IList<GoblinSmellSource> others, long staleAfterMs)
    {
        float num = Clamp01(ownLevel);
        if (!enabled || others == null)
        {
            return num;
        }
        for (int i = 0; i < others.Count; i++)
        {
            GoblinSmellSource goblinSmellSource = others[i];
            if (goblinSmellSource.AgeMs <= staleAfterMs && !(goblinSmellSource.Radius <= 0.0) && !(goblinSmellSource.Distance >= goblinSmellSource.Radius))
            {
                float num2 = Clamp01(goblinSmellSource.Level);
                if (num2 > num)
                {
                    num = num2;
                }
            }
        }
        return num;
    }

    public static float Clamp01(float value)
    {
        if (!(value > 0f))
        {
            return 0f;
        }
        if (!(value > 1f))
        {
            return value;
        }
        return 1f;
    }
}
