using System;

namespace rfmechanics;

public static class GoblinRegenRules
{
    public static GoblinRegenBand ResolveBand(int sunLight, int maxLight, RFMechanicsConfig cfg)
    {
        if (sunLight >= cfg.GoblinRegenSunLight)
        {
            return GoblinRegenBand.Sun;
        }
        if (maxLight > cfg.GoblinRegenDarkMaxLight)
        {
            return GoblinRegenBand.Lamp;
        }
        return GoblinRegenBand.Dark;
    }

    public static float Multiplier(GoblinRegenBand band, float rotLevel, RFMechanicsConfig cfg)
    {
        float num = (float)cfg.GoblinRegenDarkMultiplier;
        switch (band)
        {
        case GoblinRegenBand.Sun:
            num = (float)cfg.GoblinRegenSunMultiplier;
            break;
        case GoblinRegenBand.Lamp:
            num = (float)cfg.GoblinRegenLampMultiplier;
            break;
        }
        return num * (1f + (float)cfg.GoblinRegenRotFactor * rotLevel);
    }

    public static float RescaleHeal(float healthBefore, float healthAfterVanilla, float maxHealth, float multiplier, out float extraHp)
    {
        float num = Math.Max(0f, healthAfterVanilla - healthBefore);
        float num2 = num * multiplier;
        float num3 = Math.Min(healthBefore + num2, maxHealth);
        float num4 = num3 - healthBefore;
        extraHp = Math.Max(0f, num4 - num);
        return num3;
    }

    public static float ExtraSaturation(float extraHp, float saturationPerHp)
    {
        return extraHp * saturationPerHp;
    }
}
