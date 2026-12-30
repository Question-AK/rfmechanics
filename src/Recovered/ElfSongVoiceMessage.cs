using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class ElfSongVoiceMessage
{
    [ProtoMember(1)]
    public long EntityId;

    [ProtoMember(2)]
    public bool Playing;

    [ProtoMember(3)]
    public int Semitones;

    [ProtoMember(4)]
    public float Volume;

    [ProtoMember(5)]
    public int Seed;

    [ProtoMember(6)]
    public bool UsePlayerVoice;

    [ProtoMember(7)]
    public float NoteSeconds;

    [ProtoMember(8)]
    public bool Silent;

    [ProtoMember(9)]
    public int FlowAction;

    [ProtoMember(10)]
    public int LogX;

    [ProtoMember(11)]
    public int LogY;

    [ProtoMember(12)]
    public int LogZ;

    [ProtoMember(13)]
    public int LogFace;

    [ProtoMember(17)]
    public float HoldSeconds;

    [ProtoMember(18)]
    public bool Failed;

    [ProtoMember(19)]
    public bool Futile;
}
