using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GoblinConfigPacket
{
    [ProtoMember(1)]
    public string Json = "{}";
}
