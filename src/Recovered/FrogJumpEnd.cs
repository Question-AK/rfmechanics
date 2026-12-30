using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class FrogJumpEnd
{
    [ProtoMember(1)]
    public bool Launched;
}
