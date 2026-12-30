using Vintagestory.API.Common;

namespace rfmechanics;

internal static class SwimLine
{
    internal static double? For(EntityPlayer player, RFMechanicsConfig cfg)
    {
        switch (player.GetBehavior<PlayerRaceBehavior>()?.Race)
        {
        case PlayerRace.HalfGiant:
            if (cfg.EnableHalfGiantWater)
            {
                return HalfGiantWater.SwimLine(player, cfg);
            }
            break;
        case PlayerRace.Frog:
            if (cfg.EnableFrogWading)
            {
                return cfg.FrogSwimLineAboveFeet;
            }
            break;
        }
        return null;
    }
}
