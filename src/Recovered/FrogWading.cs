using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

internal static class FrogWading
{
    internal static bool IsWadingFrog(Entity entity)
    {
        if (entity is EntityPlayer entityPlayer && entity.FeetInLiquid && !entity.Swimming)
        {
            PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
            if (behavior == null)
            {
                return false;
            }
            return behavior.Race == PlayerRace.Frog;
        }
        return false;
    }
}
