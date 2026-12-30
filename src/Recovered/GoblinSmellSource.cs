namespace rfmechanics;

public struct GoblinSmellSource(double distance, double radius, float level, long ageMs)
{
    public double Distance = distance;

    public double Radius = radius;

    public float Level = level;

    public long AgeMs = ageMs;
}
