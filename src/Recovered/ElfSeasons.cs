using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal static class ElfSeasons
{
    public static ElfSeason At(IWorldAccessor world, BlockPos pos)
    {
        return world.Calendar.GetSeason(pos) switch
        {
            EnumSeason.Spring => ElfSeason.Spring, 
            EnumSeason.Fall => ElfSeason.Autumn, 
            EnumSeason.Winter => ElfSeason.Winter, 
            _ => ElfSeason.Summer, 
        };
    }

    public static ElfSeason Effective(RFMechanicsConfig cfg, IWorldAccessor world, BlockPos pos)
    {
        if (!cfg.EnableElfSeasonFeel)
        {
            return ElfSeason.Summer;
        }
        return At(world, pos);
    }
}
