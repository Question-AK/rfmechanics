using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OreSongHarmonyVoice
{
    [ProtoMember(1)]
    public string Asset = "unknown";

    [ProtoMember(2)]
    public float Grade;

    [ProtoMember(3)]
    public int Semitone;

    [ProtoMember(4)]
    public int StartMs;
}
