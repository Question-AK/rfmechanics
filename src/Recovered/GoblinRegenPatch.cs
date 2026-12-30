using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHealth), "ApplyRegenAndHunger")]
public static class GoblinRegenPatch
{
    [HarmonyPrefix]
    public static void Prefix(EntityBehaviorHealth __instance, out float __state)
    {
        __state = __instance.Health;
    }

    [HarmonyPostfix]
    public static void Postfix(EntityBehaviorHealth __instance, float __state)
    {
        if (__instance.entity.World.Side != EnumAppSide.Server)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableGoblinRegen || !(__instance.entity is EntityPlayer entityPlayer) || !GoblinScoutingPatch.IsGoblin(entityPlayer, config))
        {
            return;
        }
        if (__instance.Health - __state <= 0f)
        {
            return;
        }
        BlockPos pos = new BlockPos((int)entityPlayer.Pos.X, (int)(entityPlayer.Pos.Y + entityPlayer.LocalEyePos.Y), (int)entityPlayer.Pos.Z, entityPlayer.Pos.Dimension);
        int lightLevel = entityPlayer.World.BlockAccessor.GetLightLevel(pos, EnumLightLevelType.TimeOfDaySunLight);
        int lightLevel2 = entityPlayer.World.BlockAccessor.GetLightLevel(pos, EnumLightLevelType.MaxTimeOfDayLight);
        GoblinRegenBand band = GoblinRegenRules.ResolveBand(lightLevel, lightLevel2, config);
        float rotLevel = GoblinScoutingPatch.RotLevel(entityPlayer, config);
        float multiplier = GoblinRegenRules.Multiplier(band, rotLevel, config);
        float health = GoblinRegenRules.RescaleHeal(__state, __instance.Health, __instance.MaxHealth, multiplier, out var extraHp);
        __instance.Health = health;
        if (extraHp <= 0f)
        {
            return;
        }
        EntityBehaviorHunger behavior = entityPlayer.GetBehavior<EntityBehaviorHunger>();
        if (behavior != null)
        {
            IPlayer player = entityPlayer.Player;
            if (player == null || player.WorldData.CurrentGameMode != EnumGameMode.Creative)
            {
                float value = Traverse.Create(__instance).Property("SaturationPerHealthPoint").GetValue<float>();
                behavior.ConsumeSaturation(GoblinRegenRules.ExtraSaturation(extraHp, value));
            }
        }
    }
}
