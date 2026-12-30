namespace rfmechanics;

public sealed class OrcSoundLayer
{
    public string Asset = "";

    public float Pitch = 1f;

    public float Volume = 1f;

    public int DelayMs;

    public OrcSoundLayer()
    {
    }

    public OrcSoundLayer(string asset, float pitch, float volume, int delayMs)
    {
        Asset = asset;
        Pitch = pitch;
        Volume = volume;
        DelayMs = delayMs;
    }
}
