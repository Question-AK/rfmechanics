using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class ElfSenseTuning
{
    [ProtoMember(1)]
    public bool Enabled;

    [ProtoMember(2)]
    public double X;

    [ProtoMember(3)]
    public double Z;
}
