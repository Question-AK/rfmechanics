using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHealth), "OnEntityReceiveDamage")]
public static class GoblinRevealDamagePatch
{
    [HarmonyPostfix]
    public static void Postfix(EntityBehaviorHealth __instance, DamageSource damageSource, float damage)
    {
        if (damage <= 0f || __instance.entity.World.Side != EnumAppSide.Server)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null && damageSource.GetCauseEntity() is EntityPlayer entityPlayer && GoblinScoutingPatch.IsGoblin(entityPlayer, config))
        {
            long elapsedMilliseconds = __instance.entity.World.ElapsedMilliseconds;
            GoblinPanicRunModSystem.OnGoblinDamage(entityPlayer, __instance.entity, elapsedMilliseconds, config);
            if (config.EnableGoblinScouting)
            {
                double num = GoblinScatterRules.RevealSeconds(config.EnableGoblinDarkReveal, GoblinScoutingPatch.IsDark(entityPlayer, config), config.GoblinRevealSeconds, config.GoblinDarkRevealSeconds);
                long revealUntilMs = elapsedMilliseconds + (long)(num * 1000.0);
                GoblinReveal.RecordHit(__instance.entity.EntityId, entityPlayer.PlayerUID, revealUntilMs, elapsedMilliseconds);
            }
        }
    }
}
