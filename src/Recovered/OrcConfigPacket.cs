using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcConfigPacket
{
    [ProtoMember(1)]
    public string Json = "{}";
}
