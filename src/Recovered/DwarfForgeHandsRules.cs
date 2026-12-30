namespace rfmechanics;

public static class DwarfForgeHandsRules
{
    public static bool KeepsHold(bool isDwarf, bool craftingGrid, float stackTemp, double maxTemp)
    {
        if (isDwarf && !craftingGrid)
        {
            return (double)stackTemp <= maxTemp;
        }
        return false;
    }
}
