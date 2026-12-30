using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

[HarmonyPatch(typeof(Entity), "ReceiveDamage")]
public static class OrcFistDamagePatch
{
    [HarmonyPrefix]
    public static void Prefix(Entity __instance, DamageSource damageSource, ref float damage)
    {
        if (damageSource == null || !OrcFistAttackPatch.IsOrcFist(__instance, damageSource))
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null)
        {
            int band = OrcFistAttackPatch.Band;
            damage = (float)OrcFistRules.FistDamage(orcBase: OrcFistRules.BaseDamage(band, config.OrcFistDamageLean, config.OrcFistDamageStandard, config.OrcFistDamageBulky), vanillaDamage: damage);
            if (OrcFistRules.AddsKnockback(band, fist: true, twoHandedStance: false, leftHandEmpty: false))
            {
                damageSource.KnockbackStrength = (float)OrcFistRules.Knockback(damageSource.KnockbackStrength, config.OrcBulkyKnockback);
            }
        }
    }

    [HarmonyPostfix]
    public static void Postfix(Entity __instance, DamageSource damageSource, bool __result)
    {
        if (__result && damageSource != null && OrcFistAttackPatch.IsOrcFist(__instance, damageSource))
        {
            string text = RFMechanicsModSystem.Config?.OrcFistHitSound;
            if (!string.IsNullOrWhiteSpace(text))
            {
                float pitch = (float)OrcFistRules.HitPitch(OrcFistAttackPatch.Band, RFMechanicsModSystem.Config.OrcFistHitPitchBulky);
                __instance.World.PlaySoundAt(new AssetLocation(text), __instance, null, pitch);
            }
        }
    }
}
