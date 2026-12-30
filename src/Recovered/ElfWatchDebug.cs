using Vintagestory.API.Common;

namespace rfmechanics;

internal static class ElfWatchDebug
{
    internal static bool Allowed(ICoreAPI api, out string reason)
    {
        reason = "";
        ElfWatchSyncModSystem modSystem = api.ModLoader.GetModSystem<ElfWatchSyncModSystem>();
        if (modSystem != null && modSystem.Settings.ElfWatchDebugCommands)
        {
            return true;
        }
        reason = "Elf watch debug commands are off on this server (ElfWatchDebugCommands).";
        return false;
    }

    internal static OnCommandDelegate Gated(ICoreAPI api, OnCommandDelegate handler)
    {
        return (TextCommandCallingArgs args) => (!Allowed(api, out string reason)) ? TextCommandResult.Error(reason) : handler(args);
    }
}
