using Vintagestory.API.Common.Entities;

namespace rfmechanics;

public static class FrogBogStance
{
    internal const string Channel = "rfmechanics:frog-bog-v1";

    internal const string AttributeKey = "rfmechanics:bog";

    internal const string CamouflageAttributeKey = "rfmechanics:bogcamo";

    internal const string CamouflageHoldAttributeKey = "rfmechanics:bogcamohold";

    internal static bool IsActive(Entity entity)
    {
        return entity.WatchedAttributes.GetBool("rfmechanics:bog");
    }

    internal static bool IsCamouflaged(Entity entity)
    {
        return entity.WatchedAttributes.GetBool("rfmechanics:bogcamo");
    }

    internal static bool IsCamouflageHeld(Entity entity)
    {
        return entity.WatchedAttributes.GetBool("rfmechanics:bogcamohold");
    }
}
