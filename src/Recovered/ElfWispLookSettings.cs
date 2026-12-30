namespace rfmechanics;

public sealed class ElfWispLookSettings
{
    public int[] SpringCore = new int[3];

    public int[] SummerCore = new int[3];

    public int[] AutumnCore = new int[3];

    public int[] WinterCore = new int[3];

    public int[] SpringHalo = new int[3];

    public int[] SummerHalo = new int[3];

    public int[] AutumnHalo = new int[3];

    public int[] WinterHalo = new int[3];

    public double SpringHaloAlpha;

    public double SummerHaloAlpha;

    public double AutumnHaloAlpha;

    public double WinterHaloAlpha;

    public double MoonWhiten;

    public double MoonScale;

    public double DayAlpha;

    public double DuskLight;

    public double DayLight;

    public double LightEase;

    public double AimTolerance;

    public double LeafVeil;

    public double LeafVeilSeconds;

    public double LeafVeilCheck;
}
