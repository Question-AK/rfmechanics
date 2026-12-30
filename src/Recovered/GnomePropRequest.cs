using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GnomePropRequest
{
    [ProtoMember(1)]
    public bool Active;

    [ProtoMember(2)]
    public int X;

    [ProtoMember(3)]
    public int Y;

    [ProtoMember(4)]
    public int Z;

    [ProtoMember(5)]
    public string Code = "";
}
