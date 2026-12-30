namespace rfmechanics;

public static class GoblinSkitterRules
{
    public const int SourceBlock = 0;

    public const int SourceFall = 2;

    public const int SourceDrown = 3;

    public const int SourceRevive = 4;

    public const int SourceVoid = 5;

    public const int SourceSuicide = 6;

    public const int SourceInternal = 7;

    public const int SourceWeather = 12;

    public const int SourceBleed = 13;

    public const int TypeGravity = 0;

    public const int TypeFire = 1;

    public const int TypeSuffocation = 5;

    public const int TypeHeal = 6;

    public const int TypePoison = 7;

    public const int TypeHunger = 8;

    public const int TypeFrost = 10;

    public const int TypeHeat = 12;

    public static bool FromAttacker(bool hasCauseEntity, bool causeIsSelf, int damageSource, int damageType)
    {
        if (!hasCauseEntity | causeIsSelf)
        {
            return false;
        }
        switch (damageSource)
        {
        case 0:
        case 2:
        case 3:
        case 4:
        case 5:
        case 6:
        case 7:
        case 12:
        case 13:
            return false;
        default:
            switch (damageType)
            {
            case 0:
            case 1:
            case 5:
            case 6:
            case 7:
            case 8:
            case 10:
            case 12:
                return false;
            default:
                return true;
            }
        }
    }

    public static bool ShouldStart(bool attackersOnly, bool hasCauseEntity, bool causeIsSelf, int damageSource, int damageType)
    {
        if (attackersOnly)
        {
            return FromAttacker(hasCauseEntity, causeIsSelf, damageSource, damageType);
        }
        return true;
    }
}
