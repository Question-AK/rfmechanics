using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class ElfSongSite
{
    internal ElfSongAction Action { get; }

    internal BlockPos Log { get; }

    internal int Face { get; }

    internal ElfSongSite(ElfSongAction action, BlockPos log, int face)
    {
        Action = action;
        Log = log;
        Face = face;
    }
}
