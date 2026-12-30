using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GnomeTrickPerform
{
    [ProtoMember(1)]
    public string Code = "";

    [ProtoMember(2)]
    public int X;

    [ProtoMember(3)]
    public int Y;

    [ProtoMember(4)]
    public int Z;

    [ProtoMember(5)]
    public int Face = -1;

    [ProtoMember(6)]
    public float HitX;

    [ProtoMember(7)]
    public float HitY;

    [ProtoMember(8)]
    public float HitZ;
}
