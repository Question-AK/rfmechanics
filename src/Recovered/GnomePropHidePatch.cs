using HarmonyLib;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityPlayerShapeRenderer), "BeforeRender")]
internal static class GnomePropHidePatch
{
    private static bool Prepare()
    {
        return GnomePropRenderer.SpectatorField != null;
    }

    [HarmonyPostfix]
    public static void Postfix(EntityPlayerShapeRenderer __instance, ref bool ___isSpectator)
    {
        if (GnomePropRenderer.HideFromThisViewer(__instance.entity))
        {
            ___isSpectator = true;
        }
    }
}
