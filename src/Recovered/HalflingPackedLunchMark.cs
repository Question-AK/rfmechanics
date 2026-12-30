using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

internal static class HalflingPackedLunchMark
{
    public static bool IsPacked(ItemStack? stack)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableHalflingPackedLunch && stack?.Collectible is BlockMeal)
        {
            return stack.Attributes.GetBool("rfmechanics:packedlunch");
        }
        return false;
    }
}
