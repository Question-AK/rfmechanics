using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace rfmechanics;

internal static class OrcFists
{
    internal static bool IsOrc(EntityPlayer player, RFMechanicsConfig cfg)
    {
        return RaceTraits.HasTrait(player.Player, cfg.OrcTraitCode);
    }

    internal static int Band(EntityPlayer orc, RFMechanicsConfig cfg)
    {
        if (!cfg.EnableBands)
        {
            return 2;
        }
        return (int)(orc.GetBehavior<BandBehavior>()?.CurrentBand ?? BandBehavior.Band.Lean);
    }

    internal static bool HasTwoHandedStance(ItemStack? stack)
    {
        if (!(stack?.Collectible?.Attributes?.Token is JObject jObject))
        {
            return false;
        }
        if (HasKey(jObject, "TwoHandedStance"))
        {
            return true;
        }
        if (jObject.GetValue("Modes", StringComparison.OrdinalIgnoreCase) is JObject jObject2)
        {
            return jObject2.Properties().Any((JProperty mode) => mode.Value is JObject o && HasKey(o, "TwoHandedStance"));
        }
        return false;
    }

    private static bool HasKey(JObject o, string key)
    {
        JToken value = o.GetValue(key, StringComparison.OrdinalIgnoreCase);
        if (value != null)
        {
            return value.Type != JTokenType.Null;
        }
        return false;
    }
}
