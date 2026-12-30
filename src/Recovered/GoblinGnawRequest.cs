using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GoblinGnawRequest
{
    [ProtoMember(1)]
    public long EntityId;
}
