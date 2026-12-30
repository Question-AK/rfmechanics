using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GnomeTrickSelect
{
    [ProtoMember(1)]
    public string Code = "";
}
