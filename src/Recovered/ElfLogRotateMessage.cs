using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class ElfLogRotateMessage
{
    [ProtoMember(1)]
    public int X;

    [ProtoMember(2)]
    public int Y;

    [ProtoMember(3)]
    public int Z;

    [ProtoMember(4)]
    public int Dimension;
}
