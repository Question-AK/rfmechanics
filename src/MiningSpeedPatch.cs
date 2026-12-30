using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics
{
    /// <summary>
    /// Harmony postfix on CollectibleObject.GetMiningSpeed. Applies the depth/altitude mining
    /// speed curve for dwarf players and a flat stone-mining slowdown for goblins in one
    /// postfix, sequential trait checks (a player is only ever one race, no double-application risk).
    /// LANDMINE: GetMiningSpeed is virtual -- a modded tool overriding it without calling
    /// base.GetMiningSpeed silently bypasses this patch (no vanilla subclass does).
    /// Vanilla's body already reads Stats.GetBlended("miningSpeedMul") before this postfix
    /// runs, so any other writer of that stat composes multiplicatively -- no conflict.
    /// </summary>
    [HarmonyPatch(typeof(CollectibleObject), nameof(CollectibleObject.GetMiningSpeed))]
    public static class MiningSpeedPatch
    {
        private static bool loggedException = false;

        [HarmonyPostfix]
        public static void Postfix(ref float __result, IItemStack itemstack, BlockSelection blockSel, Block block, IPlayer forPlayer)
        {
            if (forPlayer?.Entity == null)
            {
                return;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null || blockSel?.Position == null || block == null)
            {
                return;
            }
            EnumBlockMaterial blockMaterial = block.GetBlockMaterial(RFMechanicsModSystem.Api.World.BlockAccessor, blockSel.Position);
            if ((blockMaterial != EnumBlockMaterial.Ore && blockMaterial != EnumBlockMaterial.Stone) || string.IsNullOrEmpty(forPlayer.Entity.WatchedAttributes.GetString("characterClass")))
            {
                return;
            }
            CharacterSystem modSystem = RFMechanicsModSystem.Api.ModLoader.GetModSystem<CharacterSystem>();
            if (modSystem == null)
            {
                return;
            }
            if (config.EnableMiningCurve && modSystem.HasTrait(forPlayer, config.DwarfTraitCode))
            {
                try
                {
                    int seaLevel = RFMechanicsModSystem.Api.World.SeaLevel;
                    double num = RFMechanicsModSystem.ComputeBonus(RFMechanicsModSystem.ComputeDepthFrac(forPlayer.Entity.World.BlockAccessor, blockSel.Position), blockSel.Position.Y, seaLevel);
                    __result *= (float)(1.0 + num);
                    return;
                }
                catch (Exception ex)
                {
                    LogExceptionOnce(ex);
                    return;
                }
            }
            if (!config.EnableGoblinStonePenalty || !modSystem.HasTrait(forPlayer, config.GoblinTraitCode))
            {
                return;
            }
            try
            {
                if (!config.EnableGoblinMiningClutterExempt || !GoblinMiningRules.Exempt(block.Code?.Path, IsClutterClass(block), config.GoblinMiningExemptCodePrefixes))
                {
                    __result *= (float)config.GoblinStoneMiningFactor;
                }
            }
            catch (Exception ex2)
            {
                LogExceptionOnce(ex2);
            }
        }

        private static bool IsClutterClass(Block block)
        {
            if (!(block is BlockClutter))
            {
                return block is BlockClutterBookshelf;
            }
            return true;
        }

        private static void LogExceptionOnce(Exception ex)
        {
            if (!loggedException)
            {
                loggedException = true;
                RFMechanicsModSystem.Api?.Logger?.Error(
                    "[rfmechanics] Exception in MiningSpeedPatch: {0}", ex);
            }
        }
    }
}