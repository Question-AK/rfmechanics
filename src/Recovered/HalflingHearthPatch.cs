using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHunger), "OnEntityReceiveSaturation")]
internal static class HalflingHearthPatch
{
    public const string PackedLunchBiteKey = "rfmechanics:packedlunchbite";

    [HarmonyPrefix]
    [HarmonyPriority(200)]
    public static void Prefix(EntityBehaviorHunger __instance, float saturation, ref float nutritionGainMultiplier)
    {
        Entity entity = __instance.entity;
        if (entity.World.Side != EnumAppSide.Server)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableHalflingHearthRule || saturation <= 0f)
        {
            return;
        }
        PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
        if (behavior == null || behavior.Race != PlayerRace.Halfling || entity.Attributes.GetBool("rfmechanics:packedlunchbite"))
        {
            return;
        }
        EntityAgent obj = entity as EntityAgent;
        int num;
        int num2;
        if (obj == null)
        {
            num = 0;
        }
        else
        {
            num = (obj.Controls.FloorSitting ? 1 : 0);
            if (num != 0)
            {
                num2 = (HasHeatNearby(entity, config.HalflingHearthRadius) ? 1 : 0);
                goto IL_008f;
            }
        }
        num2 = 0;
        goto IL_008f;
        IL_008f:
        bool heatNearby = (byte)num2 != 0;
        if (HalflingHearthRules.ShouldHalve((byte)num != 0, heatNearby))
        {
            nutritionGainMultiplier *= (float)config.HalflingAwayFromHearthNutritionMul;
        }
        else
        {
            RaceFeedbackModSystem.Send(entity, "halfling-hearth");
        }
    }

    private static bool HasHeatNearby(Entity entity, int radius)
    {
        IWorldAccessor world = entity.World;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        BlockPos asBlockPos = entity.Pos.AsBlockPos;
        BlockPos blockPos = asBlockPos.Copy();
        for (int i = -radius; i <= radius; i++)
        {
            for (int j = -radius; j <= radius; j++)
            {
                for (int k = -radius; k <= radius; k++)
                {
                    blockPos.Set(asBlockPos.X + i, asBlockPos.Y + j, asBlockPos.Z + k);
                    IHeatSource heatSource = blockAccessor.GetBlock(blockPos).GetInterface<IHeatSource>(world, blockPos);
                    if (heatSource != null && HalflingHearthRules.CountsAsHeat(heatSource.GetHeatStrength(world, blockPos, asBlockPos)))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }
}
