using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcRoarFar
{
    [ProtoMember(1)]
    public double X;

    [ProtoMember(2)]
    public double Y;

    [ProtoMember(3)]
    public double Z;

    [ProtoMember(4)]
    public int Step;
}
