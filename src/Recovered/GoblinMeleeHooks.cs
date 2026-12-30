using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

public static class GoblinMeleeHooks
{
    public static event GoblinMeleeHit? Hit;

    internal static void Raise(EntityPlayer attacker, Entity target, DamageSource source, ItemSlot? slot, ref float damage)
    {
        Hit?.Invoke(attacker, target, source, slot, ref damage);
    }
}
