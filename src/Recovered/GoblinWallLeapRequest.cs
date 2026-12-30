using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GoblinWallLeapRequest
{
    [ProtoMember(1)]
    public int Seq;
}
