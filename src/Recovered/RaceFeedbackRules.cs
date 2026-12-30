namespace rfmechanics;

public static class RaceFeedbackRules
{
    public const long ReadWindowMs = 3600L;

    public static bool IsKeyReply(string key)
    {
        switch (key)
        {
        case "rend-toobig":
        case "spit-coated":
        case "spit-full":
        case "spit-last":
        case "rend-again":
        case "spit-empty":
        case "rend-empty":
        case "rend-stale":
        case "spit-repaired":
        case "spit-invalid":
        case "spit-still-coated":
        case "gnome-walls-far":
            return true;
        default:
            return false;
        }
    }

    public static bool HeldByShownLine(long sinceLastShowMs, int priority, int lastPriority, bool transition, bool keyReply)
    {
        if (sinceLastShowMs < 3600)
        {
            if (!(transition | keyReply))
            {
                return priority <= lastPriority;
            }
            return false;
        }
        return false;
    }
}
