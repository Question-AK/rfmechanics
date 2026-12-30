using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

public static class GoblinWeaponCoat
{
    internal const string AttributeKey = "rfmechanicsGoblinCoat";

    public static int HitsLeft(ItemStack? stack)
    {
        return stack?.Attributes.GetInt("rfmechanicsGoblinCoat") ?? 0;
    }

    public static bool TryConsumeHit(Entity attacker, ItemStack stack)
    {
        if (attacker.World.Side != EnumAppSide.Server)
        {
            return false;
        }
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableGoblinWeaponCoat)
        {
            return false;
        }
        int num = HitsLeft(stack);
        if (GoblinCoatRules.IsEmpty(num))
        {
            return false;
        }
        int num2 = GoblinCoatRules.Consume(num);
        Store(stack, num2);
        attacker.World.Logger.VerboseDebug("[rfmechanics] Goblin coat hit: {0} {1} -> {2}", stack.Collectible?.Code, num, num2);
        ItemSlot itemSlot = (attacker as EntityAgent)?.RightHandItemSlot;
        if (itemSlot?.Itemstack == stack)
        {
            itemSlot.MarkDirty();
        }
        return true;
    }

    internal static bool IsMeleeWeapon(IWorldAccessor world, ItemSlot slot)
    {
        ItemStack itemstack = slot.Itemstack;
        if (itemstack == null)
        {
            return false;
        }
        return GoblinSpitKeyRules.IsMeleeWeapon(itemstack.Collectible.GetTool(slot)?.ToString() ?? "", GoblinDaggerMatch.IsDagger(world, itemstack));
    }

    internal static void Store(ItemStack stack, int hitsLeft)
    {
        if (GoblinCoatRules.IsEmpty(hitsLeft))
        {
            stack.Attributes.RemoveAttribute("rfmechanicsGoblinCoat");
        }
        else
        {
            stack.Attributes.SetInt("rfmechanicsGoblinCoat", hitsLeft);
        }
    }
}
