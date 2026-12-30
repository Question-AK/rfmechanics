using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class ElfSongSignMessage
{
    [ProtoMember(1)]
    public int X;

    [ProtoMember(2)]
    public int Y;

    [ProtoMember(3)]
    public int Z;

    [ProtoMember(4)]
    public int Face;
}
