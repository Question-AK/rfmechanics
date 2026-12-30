namespace rfmechanics;

public sealed class OrcSoundCandidate
{
    public readonly string Asset;

    public readonly string Group;

    public readonly double Seconds;

    public readonly string Source;

    public OrcSoundCandidate(string asset, string group, double seconds, string source)
    {
        Asset = asset;
        Group = group;
        Seconds = seconds;
        Source = source;
    }
}
