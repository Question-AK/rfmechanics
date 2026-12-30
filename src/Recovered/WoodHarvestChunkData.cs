using System.Collections.Generic;
using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public class WoodHarvestChunkData
{
    [ProtoMember(1)]
    public ChunkScarData Budget { get; set; } = new ChunkScarData();

    [ProtoMember(2)]
    public List<WoodHarvestTreeRecord> Trees { get; set; } = new List<WoodHarvestTreeRecord>();
}
