using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class DwarfCreakSettings
{
    [ProtoMember(1)]
    public bool Enable;

    [ProtoMember(2)]
    public double CheckSeconds;

    [ProtoMember(3)]
    public int ScanHeight;

    [ProtoMember(4)]
    public double CacheSeconds;

    [ProtoMember(5)]
    public double MinInstability;

    [ProtoMember(9)]
    public double StillSeconds;

    [ProtoMember(10)]
    public int ScanRadius = 1;

    internal static DwarfCreakSettings From(RFMechanicsConfig cfg)
    {
        return new DwarfCreakSettings
        {
            Enable = cfg.EnableDwarfCreak,
            CheckSeconds = cfg.DwarfCreakCheckSeconds,
            ScanHeight = cfg.DwarfCreakScanHeight,
            ScanRadius = cfg.DwarfCreakScanRadius,
            CacheSeconds = cfg.DwarfCreakCacheSeconds,
            MinInstability = cfg.DwarfCreakMinInstability,
            StillSeconds = cfg.DwarfCreakStillSeconds
        };
    }
}
