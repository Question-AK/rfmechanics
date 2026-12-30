using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcRendDone
{
    [ProtoMember(1)]
    public double X;

    [ProtoMember(2)]
    public double Y;

    [ProtoMember(3)]
    public double Z;
}
