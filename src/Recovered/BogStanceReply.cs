using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class BogStanceReply
{
    [ProtoMember(1)]
    public bool Active;
}
