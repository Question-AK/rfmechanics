using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class BogStanceRequest
{
    [ProtoMember(1)]
    public bool Active;
}
