using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BlockMeal), "Consume")]
internal static class HalflingPackedLunchEatPatch
{
    [HarmonyPrefix]
    public static void Prefix(IPlayer eatingPlayer, ItemSlot inSlot, out bool __state)
    {
        __state = false;
        Entity entity = eatingPlayer?.Entity;
        if (entity != null && entity.World.Side == EnumAppSide.Server && HalflingPackedLunchMark.IsPacked(inSlot?.Itemstack))
        {
            PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
            if (behavior != null && behavior.Race == PlayerRace.Halfling)
            {
                entity.Attributes.SetBool("rfmechanics:packedlunchbite", value: true);
                __state = true;
            }
        }
    }

    [HarmonyFinalizer]
    public static void Finalizer(IPlayer eatingPlayer, bool __state)
    {
        if (__state)
        {
            eatingPlayer.Entity.Attributes.RemoveAttribute("rfmechanics:packedlunchbite");
        }
    }
}
