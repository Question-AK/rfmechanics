using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace rfmechanics;

public static class GnomeCharm
{
    internal static readonly AssetLocation DullSound = new AssetLocation("game", "sounds/thud");

    public static ItemSlot? FindCharmSlot(IServerPlayer player, RFMechanicsConfig cfg)
    {
        string[] gnomeCharmItemCodes = cfg.GnomeCharmItemCodes;
        IInventory ownInventory = player.InventoryManager.GetOwnInventory("character");
        if (ownInventory != null)
        {
            foreach (ItemSlot item in ownInventory)
            {
                if (Matches(item, gnomeCharmItemCodes))
                {
                    return item;
                }
            }
        }
        ItemSlot leftHandItemSlot = player.Entity.LeftHandItemSlot;
        if (!Matches(leftHandItemSlot, gnomeCharmItemCodes))
        {
            return null;
        }
        return leftHandItemSlot;
    }

    public static void PlayDull(IServerPlayer player)
    {
        player.Entity.World.PlaySoundAt(DullSound, player.Entity, null, randomizePitch: false, 8f, 0.4f);
    }

    internal static void LogRefusal(IPlayer player, string trick, string reason)
    {
        player.Entity.World.Logger.Debug("[rfmechanics] gnome {0} refused for {1}: {2}", trick, player.PlayerName, reason);
    }

    public static bool CanSpend(IServerPlayer player, int cost, RFMechanicsConfig cfg)
    {
        ItemStack itemStack = FindCharmSlot(player, cfg)?.Itemstack;
        if (itemStack != null)
        {
            return Affordable(itemStack, cost);
        }
        return false;
    }

    public static bool TrySpend(IServerPlayer player, int cost, RFMechanicsConfig cfg)
    {
        ItemSlot itemSlot = FindCharmSlot(player, cfg);
        if (itemSlot?.Itemstack == null || !Affordable(itemSlot.Itemstack, cost))
        {
            PlayDull(player);
            return false;
        }
        ItemStack itemstack = itemSlot.Itemstack;
        CollectibleObject collectible = itemstack.Collectible;
        if (collectible.GetMaxDurability(itemstack) > 0)
        {
            collectible.DamageItem(player.Entity.World, player.Entity, itemSlot, cost);
        }
        return true;
    }

    public static bool TryRepair(ItemSlot slot, out bool full)
    {
        full = false;
        ItemStack itemstack = slot.Itemstack;
        if (itemstack == null)
        {
            return false;
        }
        CollectibleObject collectible = itemstack.Collectible;
        int maxDurability = collectible.GetMaxDurability(itemstack);
        int remainingDurability = collectible.GetRemainingDurability(itemstack);
        if (maxDurability <= 0 || remainingDurability >= maxDurability)
        {
            return false;
        }
        itemstack.Attributes.SetInt("durability", remainingDurability + 1);
        slot.MarkDirty();
        full = remainingDurability + 1 >= maxDurability;
        return true;
    }

    private static bool Affordable(ItemStack stack, int cost)
    {
        if (stack.Collectible.GetMaxDurability(stack) > 0)
        {
            return stack.Collectible.GetRemainingDurability(stack) >= cost + 1;
        }
        return true;
    }

    private static bool Matches(ItemSlot slot, string[] patterns)
    {
        AssetLocation assetLocation = slot.Itemstack?.Collectible?.Code;
        if (assetLocation == null)
        {
            return false;
        }
        for (int i = 0; i < patterns.Length; i++)
        {
            if (WildcardUtil.Match(new AssetLocation(patterns[i]), assetLocation))
            {
                return true;
            }
        }
        return false;
    }
}
