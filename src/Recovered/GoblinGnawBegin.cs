using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GoblinGnawBegin
{
    [ProtoMember(1)]
    public long EntityId;
}
