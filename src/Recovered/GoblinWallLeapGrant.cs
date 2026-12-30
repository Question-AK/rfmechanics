using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GoblinWallLeapGrant
{
    [ProtoMember(1)]
    public int Seq;

    [ProtoMember(2)]
    public bool Allowed;

    [ProtoMember(3)]
    public float Up;

    [ProtoMember(4)]
    public float Forward;

    [ProtoMember(5)]
    public float PitchUpRange;

    [ProtoMember(6)]
    public float MaxPitchDegrees;

    [ProtoMember(7)]
    public int GripReleaseMs;

    [ProtoMember(8)]
    public float CooldownSeconds;
}
