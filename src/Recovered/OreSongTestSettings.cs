using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OreSongTestSettings
{
    [ProtoMember(1)]
    public bool EnableTestCommand;

    internal static OreSongTestSettings From(RFMechanicsConfig cfg)
    {
        return new OreSongTestSettings
        {
            EnableTestCommand = cfg.EnableOreSongTestCommand
        };
    }
}
