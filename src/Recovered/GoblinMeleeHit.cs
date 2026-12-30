using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

public delegate void GoblinMeleeHit(EntityPlayer attacker, Entity target, DamageSource source, ItemSlot? slot, ref float damage);
