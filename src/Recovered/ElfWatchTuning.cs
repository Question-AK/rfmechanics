using System.Collections.Generic;
using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class ElfWatchTuning
{
    [ProtoMember(1)]
    public Dictionary<string, double> Values = new Dictionary<string, double>();
}
