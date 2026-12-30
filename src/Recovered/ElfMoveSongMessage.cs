using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class ElfMoveSongMessage
{
    [ProtoMember(1)]
    public bool HasMark;

    [ProtoMember(2)]
    public int MarkX;

    [ProtoMember(3)]
    public int MarkY;

    [ProtoMember(4)]
    public int MarkZ;

    [ProtoMember(5)]
    public bool HasGhost;

    [ProtoMember(6)]
    public int GhostX;

    [ProtoMember(7)]
    public int GhostY;

    [ProtoMember(8)]
    public int GhostZ;

    [ProtoMember(9)]
    public int Dimension;

    [ProtoMember(10)]
    public int Reason;

    [ProtoMember(11)]
    public int HintX;

    [ProtoMember(12)]
    public int HintY;

    [ProtoMember(13)]
    public int HintZ;
}
