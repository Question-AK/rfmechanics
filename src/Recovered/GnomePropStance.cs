using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

public static class GnomePropStance
{
    internal const string Channel = "rfmechanics:gnome-prop-v1";

    internal const string AttributeKey = "rfmechanics:prop";

    internal const string ActiveKey = "active";

    internal const string BlockKey = "block";

    internal static bool IsActive(Entity entity)
    {
        return entity.WatchedAttributes.GetTreeAttribute("rfmechanics:prop")?.GetBool("active") ?? false;
    }

    internal static string? BlockCode(Entity entity)
    {
        return entity.WatchedAttributes.GetTreeAttribute("rfmechanics:prop")?.GetString("block");
    }

    internal static bool HiddenFrom(EntityPlayer viewer, EntityPlayer target)
    {
        if (viewer != target && IsActive(target) && GnomeTrickModSystem.IsGnome(target))
        {
            return !GnomeTrickModSystem.IsGnome(viewer);
        }
        return false;
    }
}
