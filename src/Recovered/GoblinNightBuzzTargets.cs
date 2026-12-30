using System;
using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class GoblinNightBuzzTargets
{
    [ProtoMember(1)]
    public long[] EntityIds = Array.Empty<long>();
}
