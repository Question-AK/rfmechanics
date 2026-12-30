using ProtoBuf;
using Vintagestory.API.MathTools;

namespace rfmechanics;

[ProtoContract]
public class WoodHarvestTreeRecord
{
    [ProtoMember(1)]
    public int BaseX { get; set; }

    [ProtoMember(2)]
    public int BaseY { get; set; }

    [ProtoMember(3)]
    public int BaseZ { get; set; }

    [ProtoMember(4)]
    public int Dimension { get; set; }

    [ProtoMember(5)]
    public double LastHarvestHours { get; set; }

    [ProtoMember(6)]
    public int ScarX { get; set; }

    [ProtoMember(7)]
    public int ScarY { get; set; }

    [ProtoMember(8)]
    public int ScarZ { get; set; }

    [ProtoMember(9)]
    public int ScarFace { get; set; }

    [ProtoMember(10)]
    public bool HasScar { get; set; }

    [ProtoMember(11)]
    public double WindowStartHours { get; set; }

    [ProtoMember(12)]
    public int LogsUsed { get; set; }

    public BlockPos BasePos => new BlockPos(BaseX, BaseY, BaseZ, Dimension);

    public BlockPos ScarPos => new BlockPos(ScarX, ScarY, ScarZ, Dimension);

    public bool IsTree(BlockPos basePos)
    {
        if (BaseX == basePos.X && BaseY == basePos.Y && BaseZ == basePos.Z)
        {
            return Dimension == basePos.dimension;
        }
        return false;
    }
}
