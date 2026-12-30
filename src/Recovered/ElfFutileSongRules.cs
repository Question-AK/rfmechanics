namespace rfmechanics;

public static class ElfFutileSongRules
{
    public static ElfFutileReason FromHarvest(ElfWoodHarvestVerdict verdict, bool hasOutput)
    {
        switch (verdict)
        {
        case ElfWoodHarvestVerdict.NoAccess:
            return ElfFutileReason.NoAccess;
        case ElfWoodHarvestVerdict.TooSmall:
            return ElfFutileReason.TooSmall;
        case ElfWoodHarvestVerdict.Recovering:
            return ElfFutileReason.Recovering;
        case ElfWoodHarvestVerdict.GroveExhausted:
            return ElfFutileReason.GroveExhausted;
        default:
            if (!hasOutput)
            {
                return ElfFutileReason.NoOutput;
            }
            return ElfFutileReason.None;
        }
    }

    public static ElfFutileReason Decide(ElfSongAction action, bool markPhase, ElfFutileReason harvest, ElfFutileReason growth, bool targetIsLiving, bool anyLegalMove, bool moveAllowed)
    {
        switch (action)
        {
        case ElfSongAction.Take:
            return harvest;
        case ElfSongAction.Nurture:
            return growth;
        case ElfSongAction.Move:
            if (!targetIsLiving)
            {
                return ElfFutileReason.NotLiving;
            }
            if (markPhase)
            {
                if (!anyLegalMove)
                {
                    return ElfFutileReason.NoLegalMove;
                }
                return ElfFutileReason.None;
            }
            if (!moveAllowed)
            {
                return ElfFutileReason.MoveBlocked;
            }
            return ElfFutileReason.None;
        default:
            return ElfFutileReason.None;
        }
    }
}
