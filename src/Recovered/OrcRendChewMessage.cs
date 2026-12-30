using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcRendChewMessage
{
    [ProtoMember(1)]
    public long EntityId;

    [ProtoMember(2)]
    public bool Start;
}
