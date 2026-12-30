using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class FrogJumpGrant
{
    [ProtoMember(1)]
    public int Seq;

    [ProtoMember(2)]
    public bool Allowed;

    [ProtoMember(3)]
    public bool Thirsty;

    [ProtoMember(4)]
    public float ChargeSeconds;

    [ProtoMember(5)]
    public float StartFraction;

    [ProtoMember(6)]
    public float BaseUp;

    [ProtoMember(7)]
    public float FullUp;

    [ProtoMember(8)]
    public float Forward;

    [ProtoMember(9)]
    public int ForwardDelayMs;

    [ProtoMember(10)]
    public int ForwardEaseMs;

    [ProtoMember(11)]
    public int ForwardMaxMs;
}
