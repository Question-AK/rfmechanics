using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class FrogJumpStart
{
    [ProtoMember(1)]
    public int Kind;

    [ProtoMember(2)]
    public int Seq;
}
