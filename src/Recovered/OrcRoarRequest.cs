using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcRoarRequest
{
    [ProtoMember(1)]
    public bool Tap = true;
}
