using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using System;

namespace rfmechanics
{
    [HarmonyPatch(typeof(AiTaskBaseTargetable), "CanSensePlayer")]
    public static class GoblinScoutingBaseTargetablePatch
    {
        public struct SenseState
        {
            public bool forcedStat;

            public bool insideStance;
        }

        [HarmonyPrefix]
        public static void Prefix(AiTaskBaseTargetable __instance, EntityPlayer eplr, double range, out SenseState __state)
        {
            __state = default;
            float blended = eplr.Stats.GetBlended("animalSeekingRange");
            float vanillaSneakFactor = ((eplr.Controls.Sneak && eplr.OnGround) ? 0.6f : 1f);
            float factor = GoblinScoutingPatch.GetFactor(GoblinScoutingPatch.GetTaskEntity(__instance), eplr, blended, vanillaSneakFactor, (float)range, out var applies, out var insideStance, out var _);
            if (applies)
            {
                __state.insideStance = insideStance;
                float num = GoblinScoutingRules.ForcedSeekingStat(factor, vanillaSneakFactor);
                EntityFloatStats entityFloatStats = eplr.Stats["animalSeekingRange"];
                if (entityFloatStats != null)
                {
                    entityFloatStats.ValuesByKey["rfmechanics-scouting"] = new EntityStat<float>
                    {
                        Value = num - blended
                    };
                    __state.forcedStat = true;
                }
            }
        }

        [HarmonyPostfix]
        public static void Postfix(AiTaskBaseTargetable __instance, EntityPlayer eplr, bool __result, SenseState __state)
        {
            if (!__result || !__state.insideStance || eplr.World.Side != EnumAppSide.Server)
            {
                return;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableGoblinScouting && GoblinScoutingPatch.IsGoblin(eplr, config))
            {
                Entity taskEntity = GoblinScoutingPatch.GetTaskEntity(__instance);
                if (taskEntity != null)
                {
                    long elapsedMilliseconds = eplr.World.ElapsedMilliseconds;
                    long revealUntilMs = elapsedMilliseconds + (long)(config.GoblinSightRevealSeconds * 1000.0);
                    GoblinReveal.RecordSight(taskEntity.EntityId, eplr.PlayerUID, revealUntilMs, elapsedMilliseconds);
                }
            }
        }

        [HarmonyFinalizer]
        public static void Finalizer(EntityPlayer eplr, SenseState __state)
        {
            if (__state.forcedStat)
            {
                eplr.Stats["animalSeekingRange"]?.ValuesByKey.Remove("rfmechanics-scouting");
            }
        }

    }

    [HarmonyPatch(typeof(AiTaskBaseTargetableR), "GetDetectionRangeMultiplier")]
    public static class GoblinScoutingRangedTargetablePatch
    {
        [HarmonyPostfix]
        public static void Postfix(AiTaskBaseTargetableR __instance, Entity target, ref float __result)
        {
            if (target is EntityPlayer entityPlayer)
            {
                float blended = entityPlayer.Stats.GetBlended("animalSeekingRange");
                AiTaskBaseTargetableConfig value = Traverse.Create(__instance).Property("Config").GetValue<AiTaskBaseTargetableConfig>();
                float vanillaSneakFactor = 1f;
                if (value != null && entityPlayer.Controls.Sneak && entityPlayer.OnGround)
                {
                    vanillaSneakFactor = value.SneakRangeReduction;
                }
                double currentRange = GoblinScoutingRangedCheckPatch.CurrentRange;
                float baseRange = ((currentRange > 0.0) ? ((float)currentRange) : (value?.SeekingRange ?? 25f));
                Entity taskEntity = GoblinScoutingPatch.GetTaskEntity(__instance);
                float factor = GoblinScoutingPatch.GetFactor(taskEntity, entityPlayer, blended, vanillaSneakFactor, baseRange, out var applies, out var insideStance, out var _);
                if (applies)
                {
                    GoblinScoutingRangedCheckPatch.PendingApplies = true;
                    GoblinScoutingRangedCheckPatch.PendingInsideStance = insideStance;
                    GoblinScoutingRangedCheckPatch.PendingGoblinUid = entityPlayer.PlayerUID;
                    GoblinScoutingRangedCheckPatch.PendingCreatureEntityId = taskEntity?.EntityId ?? 0;
                    float num = ((value != null && value.IgnoreTargetLightLevel) ? 1f : Traverse.Create(__instance).Method("GetTargetLightLevelRangeMultiplier", target).GetValue<float>());
                    __result = num * factor;
                }
            }
        }
    }

    internal static class GoblinScoutingPatch
    {
        internal static Entity? GetTaskEntity(object task)
            => Traverse.Create(task).Field("entity").GetValue<Entity>();

        internal static float GetFactor(Entity? source, EntityPlayer player, float traitFactor, float vanillaSneakFactor, float baseRange, out bool applies, out bool insideStance, out GoblinScoutingState state)
        {
            applies = false;
            insideStance = false;
            state = GoblinScoutingState.None;
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null || !config.EnableGoblinScouting || source == null)
            {
                return 1f;
            }
            if (!IsGoblin(player, config))
            {
                return 1f;
            }
            applies = true;
            bool flag = GoblinScoutingRules.MatchesFamily(source.Code?.Path, config.GoblinScoutingDrifterFamilyCodes);
            bool rangedRotFamily = flag && GoblinScoutingRules.MatchesFamily(source.Code?.Path, config.GoblinScoutingRangedRotFamilyCodes);
            bool animalFamily = GoblinScoutingRules.MatchesFamily(source.Code?.Path, config.GoblinScoutingAnimalFamilyCodes);
            bool dark = IsDark(player, config);
            bool emittingHeldLight = HasEmittingHeldLight(player);
            double num = source.Pos.DistanceTo(player.Pos);
            bool flag2 = num <= config.GoblinAlwaysDetectBlocks;
            bool freeHandWallClimb = GoblinClimbingPatch.IsFreeHandWallClimbing(player);
            int freeHands = GoblinClimbingPatch.FreeHandCount(player);
            bool sprinting = player.Controls.Sprint && player.Controls.TriesToMove;
            long elapsedMilliseconds = player.World.ElapsedMilliseconds;
            bool revealed = GoblinReveal.IsHitRevealed(source.EntityId, player.PlayerUID, elapsedMilliseconds);
            if (GoblinNestRules.Blinds(config.EnableGoblinNest, GoblinNest.IsNesting(player.EntityId), source.Code?.Path, config.GoblinNestBlindCodes, revealed))
            {
                return 0f;
            }
            bool revealed2 = GoblinReveal.IsRevealed(source.EntityId, player.PlayerUID, elapsedMilliseconds);
            float rotLevel = RotLevel(player, config);
            float rfmStateFactor = GoblinScoutingRules.ResolveFactor(flag, rangedRotFamily, animalFamily, dark, emittingHeldLight, flag2, player.Controls.Sneak, player.OnGround, freeHandWallClimb, freeHands, sprinting, baseRange, rotLevel, config, out state);
            float stanceFactor = GoblinScoutingRules.CombineDetection(traitFactor, vanillaSneakFactor, rfmStateFactor, flag, dark, revealed: false, flag2, emittingHeldLight, config.GoblinMaxStealth);
            insideStance = GoblinScoutingRules.InsideStanceRange(num, baseRange, stanceFactor);
            return GoblinScoutingRules.CombineDetection(traitFactor, vanillaSneakFactor, rfmStateFactor, flag, dark, revealed2, flag2, emittingHeldLight, config.GoblinMaxStealth);
        }

        internal static float RotLevel(EntityPlayer player, RFMechanicsConfig cfg)
        {
            bool flag = GoblinRotAuraRegistry.AllSources.TryGetValue(player.EntityId, out var value);
            if (!cfg.EnableGoblinAuraLevelBonuses)
            {
                if (!flag)
                {
                    return 0f;
                }
                return Math.Clamp(value.Intensity, 0f, 1f);
            }
            long staleAfterMs = (long)(3.0 * cfg.GoblinRotAuraTickInterval * 1000.0);
            return GoblinRotAuraRegistry.SharedLevelAt(player.EntityId, player.Pos.XYZ, player.Pos.Dimension, flag ? value.Level : 0f, player.World.ElapsedMilliseconds, staleAfterMs, cfg.EnableGoblinSharedSmell);
        }

        internal static bool IsGoblin(EntityPlayer player, RFMechanicsConfig cfg)
        {
            IPlayer player2 = player.World?.PlayerByUid(player.PlayerUID);
            if (player2 != null)
            {
                return RaceTraits.HasTrait(player2, cfg.GoblinTraitCode);
            }
            return false;
        }

        internal static bool IsDark(EntityPlayer player, RFMechanicsConfig cfg)
        {
            BlockPos sample = new((int)player.Pos.X, (int)(player.Pos.Y + player.LocalEyePos.Y), (int)player.Pos.Z, player.Pos.Dimension);
            return player.World.BlockAccessor.GetLightLevel(sample, EnumLightLevelType.MaxTimeOfDayLight) <= cfg.GoblinScoutingMaxAmbientLight;
        }

        internal static bool HasEmittingHeldLight(EntityPlayer player)
            => SlotEmits(player, player.RightHandItemSlot) || SlotEmits(player, player.LeftHandItemSlot);

        private static bool SlotEmits(EntityPlayer player, ItemSlot? slot)
        {
            ItemStack? stack = slot?.Itemstack;
            if (stack?.Collectible == null) return false;
            byte[] light = stack.Collectible.GetLightHsv(player.World.BlockAccessor, null, stack);
            return light != null && light.Length > 2 && light[2] > 0;
        }
    }
}
