namespace rfmechanics;

public static class ElfSeasonRules
{
    public static double HoldFactor(ElfSeason season, double spring, double summer, double autumn, double winter)
    {
        return season switch
        {
            ElfSeason.Spring => spring, 
            ElfSeason.Autumn => autumn, 
            ElfSeason.Winter => winter, 
            _ => summer, 
        };
    }

    public static int Semitones(ElfSeason season, int spring, int summer, int autumn, int winter)
    {
        return season switch
        {
            ElfSeason.Spring => spring, 
            ElfSeason.Autumn => autumn, 
            ElfSeason.Winter => winter, 
            _ => summer, 
        };
    }

    public static void Tint(ElfSeason season, out int r, out int g, out int b)
    {
        switch (season)
        {
        case ElfSeason.Spring:
            r = 200;
            g = 235;
            b = 200;
            break;
        case ElfSeason.Autumn:
            r = 235;
            g = 190;
            b = 130;
            break;
        case ElfSeason.Winter:
            r = 200;
            g = 220;
            b = 240;
            break;
        default:
            r = 240;
            g = 228;
            b = 180;
            break;
        }
    }
}
