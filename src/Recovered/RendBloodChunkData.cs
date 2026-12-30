using System.Collections.Generic;
using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class RendBloodChunkData
{
    [ProtoMember(1)]
    public Dictionary<int, double> PaintedDay { get; set; } = new Dictionary<int, double>();
}
