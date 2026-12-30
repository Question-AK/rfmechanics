using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcBiggestHolder
{
    [ProtoMember(1)]
    public string Uid = "";

    [ProtoMember(2)]
    public long ClaimedUtcMs;

    [ProtoMember(3)]
    public long KeepOnlineMs;

    [ProtoMember(4)]
    public long LastLoginUtcMs;

    [ProtoMember(5)]
    public bool HasPos;

    [ProtoMember(6)]
    public double X;

    [ProtoMember(7)]
    public double Y;

    [ProtoMember(8)]
    public double Z;
}
