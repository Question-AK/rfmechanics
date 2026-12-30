using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

internal static class HalfGiantWater
{
    internal static bool Applies(EntityPlayer player, RFMechanicsConfig? cfg) =>
        cfg?.EnableHalfGiantWater == true && player.GetBehavior<PlayerRaceBehavior>()?.Race == PlayerRace.HalfGiant;

    // Measured from the live eye, so sneaking lowers it the way it lowers vanilla's SelectionBox-based line.
    internal static double SwimLine(EntityPlayer player, RFMechanicsConfig cfg) =>
        player.LocalEyePos.Y - cfg.HalfGiantSwimLineBelowEye;
}
