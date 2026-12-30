using ProtoBuf;
using Vintagestory.API.MathTools;

namespace rfmechanics;

[ProtoContract]
public class GrowthSongRecord
{
    [ProtoMember(1)]
    public int X { get; set; }

    [ProtoMember(2)]
    public int Y { get; set; }

    [ProtoMember(3)]
    public int Z { get; set; }

    [ProtoMember(4)]
    public int Dimension { get; set; }

    [ProtoMember(5)]
    public double LastSungHours { get; set; }

    internal bool Is(BlockPos pos)
    {
        if (X == pos.X && Y == pos.Y && Z == pos.Z)
        {
            return Dimension == pos.dimension;
        }
        return false;
    }
}
