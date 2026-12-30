using HarmonyLib;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch(typeof(InventoryBase), "DropSlotIfHot")]
public static class DwarfForgeHandsPatch
{
    [HarmonyPrefix]
    public static bool Prefix(InventoryBase __instance, ItemSlot slot, IPlayer player)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableDwarfForgeHands)
        {
            return true;
        }
        if (player == null || __instance.Api == null || __instance.Api.Side == EnumAppSide.Client || slot.Empty)
        {
            return true;
        }
        if (player.WorldData.CurrentGameMode == EnumGameMode.Creative)
        {
            return true;
        }
        EntityPlayer entity = player.Entity;
        bool flag = entity != null && entity.GetBehavior<PlayerRaceBehavior>()?.Race == PlayerRace.Dwarf;
        if (!flag)
        {
            return true;
        }
        bool craftingGrid = slot.Inventory?.ClassName == "craftinggrid";
        float temperature = slot.Itemstack.Collectible.GetTemperature(__instance.Api.World, slot.Itemstack);
        return !DwarfForgeHandsRules.KeepsHold(flag, craftingGrid, temperature, config.DwarfBareHandMaxTemp);
    }
}
