using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcRendRequest
{
    [ProtoMember(1)]
    public long EntityId;

    [ProtoMember(2)]
    public bool Begin;
}
