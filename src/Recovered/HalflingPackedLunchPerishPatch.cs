using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BlockContainer), "GetContainingTransitionModifierContained")]
internal static class HalflingPackedLunchPerishPatch
{
    [HarmonyPostfix]
    public static void Postfix(ItemSlot inSlot, EnumTransitionType transType, ref float __result)
    {
        if (HalflingPackedLunchMark.IsPacked(inSlot?.Itemstack))
        {
            __result *= HalflingPackedLunchRules.PerishModifier(packed: true, transType == EnumTransitionType.Perish, RFMechanicsModSystem.Config.HalflingPackedLunchPerishMul);
        }
    }
}
