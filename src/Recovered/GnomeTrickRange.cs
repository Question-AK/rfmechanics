using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GnomeTrickRange
{
    [ProtoMember(1)]
    public float NoiseAimRange;
}
