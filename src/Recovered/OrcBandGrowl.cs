using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

internal static class OrcBandGrowl
{
    private const string Fallback = "game:sounds/creature/animal-eat1";

    public static void Play(Entity orc, RFMechanicsConfig cfg)
    {
        string orcStomachGrowlSound = cfg.OrcStomachGrowlSound;
        if (!string.IsNullOrWhiteSpace(orcStomachGrowlSound))
        {
            AssetLocation location = new AssetLocation(OrcSoundPlayback.Resolve(orc.World.Api, orcStomachGrowlSound, "game:sounds/creature/animal-eat1"));
            orc.World.PlaySoundAt(location, orc, null, (float)cfg.OrcStomachGrowlPitch, (float)cfg.OrcStomachGrowlRange, (float)cfg.OrcStomachGrowlVolume);
        }
    }
}
