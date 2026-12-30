using System;
using ProtoBuf;

namespace rfmechanics;

[ProtoContract]
public sealed class OreSongChoirPartner
{
    [ProtoMember(1)]
    public int Id;

    [ProtoMember(2)]
    public OreSongHarmonyVoice[] Voices = Array.Empty<OreSongHarmonyVoice>();
}
