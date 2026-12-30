using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.Client.NoObf;

namespace rfmechanics;

[HarmonyPatch(typeof(HudElementBlockAndEntityInfo), "Every15ms")]
internal static class GnomePropAimHudPatch
{
    private static bool Prepare()
    {
        if (AccessTools.Method(typeof(HudElementBlockAndEntityInfo), "Every15ms") != null && AccessTools.Field(typeof(HudElementBlockAndEntityInfo), "currentEntity") != null && AccessTools.Field(typeof(HudElementBlockAndEntityInfo), "currentBlock") != null)
        {
            return AccessTools.Field(typeof(HudElementBlockAndEntityInfo), "capi") != null;
        }
        return false;
    }

    [HarmonyPrefix]
    public static bool Prefix(ICoreClientAPI ___capi, ref Entity? ___currentEntity, ref Block? ___currentBlock)
    {
        EntityPlayer entityPlayer = ___capi.World.Player?.Entity;
        if (entityPlayer == null || !(___capi.World.Player.CurrentEntitySelection?.Entity is EntityPlayer target) || !GnomePropStance.HiddenFrom(entityPlayer, target))
        {
            return true;
        }
        ___currentEntity = null;
        ___currentBlock = null;
        return false;
    }
}
