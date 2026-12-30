using System.Collections.Generic;
using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public class GrowthSongChunkData
{
    [ProtoMember(1)]
    public List<GrowthSongRecord> Spots { get; set; } = new List<GrowthSongRecord>();
}
