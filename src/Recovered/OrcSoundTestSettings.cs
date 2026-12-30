using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcSoundTestSettings
{
    [ProtoMember(1)]
    public bool EnableTestCommand;
}
