using System.Text;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BlockMeal), "GetHeldItemInfo")]
internal static class HalflingPackedLunchTooltipPatch
{
    [HarmonyPostfix]
    public static void Postfix(ItemSlot inSlot, StringBuilder dsc)
    {
        if (HalflingPackedLunchMark.IsPacked(inSlot?.Itemstack))
        {
            dsc.AppendLine(Lang.Get("rfmechanics:packedlunch-tooltip"));
        }
    }
}
