using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class GoblinFesterModSystem : ModSystem
{
    private static ICoreServerAPI? sapi;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        GoblinMeleeHooks.Hit += OnHit;
    }

    private static void OnHit(EntityPlayer attacker, Entity target, DamageSource source, ItemSlot? slot, ref float damage)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableGoblinFester)
        {
            return;
        }
        ItemStack itemStack = slot?.Itemstack;
        if (slot != null && itemStack != null && target.Alive && target.GetBehavior<EntityBehaviorHealth>() != null && GoblinWeaponCoat.TryConsumeHit(attacker, itemStack))
        {
            slot.MarkDirty();
            int num;
            if (target is EntityPlayer)
            {
                ICoreServerAPI? coreServerAPI = sapi;
                num = ((coreServerAPI != null && coreServerAPI.ModLoader.GetModSystem<GoblinDropStrikeModSystem>()?.IsDropStrike(attacker, itemStack, config) == true) ? 1 : 0);
            }
            else
            {
                num = 0;
            }
            bool dropStrikeOnPlayer = (byte)num != 0;
            GoblinFester.Mark(target, GoblinFesterRules.MarkSeconds(dropStrikeOnPlayer, config.GoblinFesterSeconds, config.GoblinFesterDropStrikeSeconds), config);
        }
    }

    public override void Dispose()
    {
        GoblinMeleeHooks.Hit -= OnHit;
        sapi = null;
        base.Dispose();
    }
}
