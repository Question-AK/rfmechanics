using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using System.Runtime.CompilerServices;

namespace rfmechanics
{
    /// <summary>
    /// Lets Goblins climb living tree trunks (shared classifier, same as Elf) and raw
    /// natural rock (whitelist below) as if they were ladders, at plain vanilla ladder speed --
    /// no saturation cost, since vanilla's own baseline hunger drain has no IsClimbing-specific
    /// term at all (only Dwarf's ClimbSaturationPatch is a deliberately ADDED cost).
    /// Parallel to TreeClimbingPatch (Elf), not an extension of it: raw rock is never vanilla
    /// Climbable-flagged, so the dwarf-style extension-of-vanilla-ladder-detection shape never
    /// fires for it -- only TreeClimbingPatch's self-contained-scan shape generalizes. The two
    /// patches share ClimbCornerTraversal for face selection and corner wrapping; only the block
    /// filter below is goblin-specific.
    /// Rock and dry-earth climbing additionally require the Clamber stance (GoblinClamberStance),
    /// so a goblin doesn't stick to ordinary terrain walls during ordinary work; trunks are ungated
    /// like the Elf's. Tree, rock and earth climbing are independently toggleable; the rock
    /// whitelist (GoblinRockClimbCodePrefixes) covers raw rock plus rough worked-stone/masonry
    /// families and the earth list (GoblinEarthClimbCodes) covers bare/packed earth and ground
    /// cover -- see the config's doc comments for the different match rules the two use. Chiseled logs/rock (BlockEntityMicroBlock) are climbable
    /// via the same fallback TreeClimbingPatch.IsClimbableLog uses for Elves -- see
    /// GoblinClimbFilter.
    /// </summary>
    [HarmonyPatch(typeof(EntityBehaviorControlledPhysics))]
    public static class GoblinClimbingPatch
    {
        private static bool loggedException = false;

        private static readonly ClimbCornerTraversal corners = new();

        private static readonly ConditionalWeakTable<Entity, StrongBox<long>> gripReleaseUntil = new ConditionalWeakTable<Entity, StrongBox<long>>();

        [HarmonyPatch("MotionAndCollision")]
        [HarmonyPostfix]
        public static void MotionAndCollisionPostfix(EntityBehaviorControlledPhysics __instance, EntityPos pos, EntityControls controls, float dt)
        {
            try
            {
                if (!TryGetGoblin(__instance, out Entity entity))
                {
                    return;
                }
                if (GripReleased(entity))
                {
                    corners.Forget(entity);
                    return;
                }
                if (OnNativeLadder(__instance, entity, pos, controls))
                {
                    corners.Forget(entity);
                    return;
                }
                int num = FreeHandCount((EntityPlayer)entity);
                if (num == 0)
                {
                    corners.ForgetFreeHandGrip(entity);
                }
                if (corners.TryGetGrip(entity, pos, BuildFilter(entity, num), CornersEnabled(), out var grip))
                {
                    float motionFactor = grip.MotionFactor;
                    if (controls.Jump)
                    {
                        pos.Motion.Y = __instance.climbDownSpeed * dt * 60f * motionFactor;
                    }
                    else if (controls.Sneak)
                    {
                        pos.Motion.Y = Math.Max((0f - __instance.climbUpSpeed) * motionFactor, pos.Motion.Y - (double)(__instance.climbUpSpeed * motionFactor));
                    }
                    else
                    {
                        pos.Motion.Y = 0.0;
                    }
                }
            }
            catch (Exception ex)
            {
                LogExceptionOnce(ex);
            }
        }

        [HarmonyPatch("ApplyTests")]
        [HarmonyPostfix]
        public static void ApplyTestsPostfix(EntityBehaviorControlledPhysics __instance, EntityPos pos, EntityControls controls)
        {
            try
            {
                if (!TryGetGoblin(__instance, out Entity entity))
                {
                    return;
                }
                if (GripReleased(entity))
                {
                    corners.Forget(entity);
                    return;
                }
                int num = FreeHandCount((EntityPlayer)entity);
                if (num == 0)
                {
                    corners.ForgetFreeHandGrip(entity);
                }
                if (controls.IsClimbing)
                {
                    corners.Forget(entity);
                }
                else
                {
                    corners.Update(entity, pos, controls, BuildFilter(entity, num), CornersEnabled(), RFMechanicsModSystem.Config?.GoblinCornerGraceTicks ?? 0);
                }
            }
            catch (Exception ex)
            {
                LogExceptionOnce(ex);
            }
        }

        /// <summary>charClass null check is load-bearing (HasTrait returns true for a null class
        /// by default). Does not gate on the individual tree/rock/earth toggles here -- those are
        /// per-match-group toggles inside the filter, so one toggle off and another on
        /// still gets partial climbing.</summary>
        private static bool TryGetGoblin(EntityBehaviorControlledPhysics behavior, out Entity? entity)
        {
            entity = null;

            var cfg = RFMechanicsModSystem.Config;
            if (cfg == null) return false;
            if (!cfg.EnableGoblinTreeClimbing && !cfg.EnableGoblinRockClimbing && !cfg.EnableGoblinEarthClimbing) return false;

            Entity candidate = behavior.entity;
            if (candidate is not EntityPlayer player) return false;
            if (candidate.Properties.CanClimb != true) return false;

            IPlayer iplayer = player.World.PlayerByUid(player.PlayerUID);
            if (!RaceTraits.HasTrait(iplayer, cfg.GoblinTraitCode)) return false;

            entity = candidate;
            return true;
        }

        private static bool CornersEnabled() => RFMechanicsModSystem.Config?.EnableGoblinCornerTraversal == true;

        /// <summary>Purely mirrors native ApplyTests climb acquisition before the wall-motion seam.</summary>
        private static bool OnNativeLadder(EntityBehaviorControlledPhysics behavior, Entity entity, EntityPos pos, EntityControls controls)
        {
            if (!entity.Properties.CanClimb) return false;

            bool canClimbAnywhere = entity.Properties.CanClimbAnywhere && entity.Alive;
            int layer = canClimbAnywhere ? BlockLayersAccess.Default : BlockLayersAccess.Solid;
            int height = (int)Math.Ceiling(entity.CollisionBox.Y2);
            // Native acquisition truncates toward zero; flooring selects different blocks at negative coordinates.
            int x = (int)pos.X;
            int baseY = (int)pos.Y;
            int z = (int)pos.Z;
            float touchDistance = entity.Properties.ClimbTouchDistance;
            var entityBox = new Cuboidd().SetAndTranslate(entity.CollisionBox, pos.X, pos.Y, pos.Z);
            IBlockAccessor blockAccessor = entity.World.BlockAccessor;
            BlockPos scanPos = new(pos.Dimension);

            scanPos.Set(x, baseY, z);
            if (HasNativeClimbContact(blockAccessor, scanPos, baseY, height, layer, canClimbAnywhere, entityBox, touchDistance, entity.OnGround,
                behavior.climbAnywhereStepThreshold, (float)(pos.Y - baseY), false)) return true;

            if (controls.IsStepping) return false;

            for (int offset = 0; offset < 4; offset++)
            {
                scanPos.IterateHorizontalOffsets(offset);
                if (HasNativeClimbContact(blockAccessor, scanPos, baseY, height, layer, canClimbAnywhere, entityBox, touchDistance, entity.OnGround,
                    behavior.climbAnywhereStepThreshold, (float)(pos.Y - baseY), true)) return true;
            }

            return false;
        }

        private static bool HasNativeClimbContact(IBlockAccessor blockAccessor, BlockPos scanPos, int baseY, int height, int layer,
            bool canClimbAnywhere, Cuboidd entityBox, float touchDistance, bool onGround, float stepThreshold,
            float fractionalY, bool requireStepHeight)
        {
            for (int dy = 0; dy < height; dy++)
            {
                scanPos.Y = baseY + dy;
                Block block = blockAccessor.GetBlock(scanPos, layer);
                if (!block.IsClimbable(scanPos) && !canClimbAnywhere) continue;

                Cuboidf[] collisionBoxes = block.GetCollisionBoxes(blockAccessor, scanPos);
                if (collisionBoxes == null) continue;

                for (int boxIndex = 0; boxIndex < collisionBoxes.Length; boxIndex++)
                {
                    Cuboidf box = collisionBoxes[boxIndex];
                    if (requireStepHeight && onGround && box.Y2 <= stepThreshold + fractionalY) continue;
                    if (entityBox.ShortestDistanceFrom(box, scanPos) < touchDistance) return true;
                }
            }

            return false;
        }

        /// <summary>Null when nothing is currently grippable, which the scan takes as an immediate
        /// miss. Rebuilt per tick because the Clamber stance can drop rock and earth mid-climb.</summary>
        private static GoblinClimbFilter? BuildFilter(Entity entity, int freeHands)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null)
            {
                return null;
            }
            bool flag = GoblinClamberStance.AllowsWallClimb(entity, config);
            bool flag2 = config.EnableGoblinTreeClimbing && (!config.EnableGoblinTreeClimbStanceOnly | flag);
            bool flag3 = !config.EnableGoblinFreeHandClimbing || freeHands > 0;
            bool flag4 = config.EnableGoblinRockClimbing & flag & flag3;
            bool flag5 = config.EnableGoblinEarthClimbing & flag & flag3;
            if (!flag2 && !flag4 && !flag5)
            {
                return null;
            }
            float wallMotionFactor = ((!config.EnableGoblinFreeHandClimbing || freeHands >= 2) ? 1f : ((float)config.GoblinFreeHandOneHandWallSpeedFactor));
            return new GoblinClimbFilter(flag2, flag4, flag5, wallMotionFactor, config.GoblinRockClimbCodePrefixes ?? Array.Empty<string>(), config.GoblinEarthClimbCodes ?? Array.Empty<string>());
        }

        internal static bool IsFreeHandWallClimbing(EntityPlayer player)
            => corners.HasFreeHandGrip(player);

        internal static BlockFacing? HeldWallFace(EntityPlayer player)
        {
            return corners.HeldFace(player);
        }

        internal static void ReleaseGrip(Entity entity, long untilMs)
        {
            gripReleaseUntil.AddOrUpdate(entity, new StrongBox<long>(untilMs));
            corners.Forget(entity);
        }

        private static bool GripReleased(Entity entity)
        {
            if (gripReleaseUntil.TryGetValue(entity, out StrongBox<long> value))
            {
                return entity.World.ElapsedMilliseconds < value.Value;
            }
            return false;
        }

        internal static int FreeHandCount(EntityPlayer player)
        {
            return (HandIsFree(player, player.RightHandItemSlot) ? 1 : 0) + (HandIsFree(player, player.LeftHandItemSlot) ? 1 : 0);
        }

        private static bool HandIsFree(EntityPlayer player, ItemSlot? slot)
        {
            if (slot == null || slot.Empty)
            {
                return true;
            }
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableGoblinDaggerFreeHand)
            {
                return GoblinDaggerMatch.IsDagger(player.World, slot.Itemstack);
            }
            return false;
        }

        private sealed class GoblinClimbFilter : IClimbBlockFilter
        {
            private readonly bool checkTrees, checkRock, checkEarth;
            private readonly float wallMotionFactor;
            private readonly string[] rockPrefixes;
            private readonly string[] earthCodes;

            internal GoblinClimbFilter(bool checkTrees, bool checkRock, bool checkEarth, float wallMotionFactor, string[] rockPrefixes, string[] earthCodes)
            {
                this.checkTrees = checkTrees;
                this.checkRock = checkRock;
                this.checkEarth = checkEarth;
                this.wallMotionFactor = wallMotionFactor;
                this.rockPrefixes = rockPrefixes;
                this.earthCodes = earthCodes;
            }

            public ClimbGrip GetGrip(IWorldAccessor world, Block block, BlockPos pos)
            {
                if (checkTrees && TreeBlockClassifier.IsLivingTrunk(world, block, pos)) return ClimbGrip.Full;
                if (MatchesNonTreePath(block?.Code?.Path)) return new ClimbGrip(wallMotionFactor, true);

                BlockEntity blockEntity = world.BlockAccessor.GetBlockEntity(pos);
                if (blockEntity is BlockEntityMicroBlock micro && micro.BlockIds != null)
                {
                    foreach (int id in micro.BlockIds)
                    {
                        string? path = world.GetBlock(id)?.Code?.Path;
                        if (checkTrees && TreeBlockClassifier.IsLivingTrunkPath(path)) return ClimbGrip.Full;
                        if (MatchesNonTreePath(path)) return new ClimbGrip(wallMotionFactor, true);
                    }
                }

                return ClimbGrip.None;
            }

            private bool MatchesNonTreePath(string? path)
            {
                if (path == null) return false;
                return (checkRock && MatchesAnyPrefix(path, rockPrefixes))
                    || (checkEarth && MatchesAnyCode(path, earthCodes));
            }
        }

        /// <summary>Bare code or code-plus-variant, not a raw prefix: "cob" must hit cob without
        /// also hitting the cobblestone family.</summary>
        private static bool MatchesAnyCode(string path, string[] codes)
        {
            for (int i = 0; i < codes.Length; i++)
            {
                string code = codes[i];
                if (string.IsNullOrEmpty(code)) continue;
                if (path.Length == code.Length ? path == code
                    : path.Length > code.Length && path[code.Length] == '-' && path.StartsWith(code)) return true;
            }
            return false;
        }

        private static bool MatchesAnyPrefix(string path, string[] prefixes)
        {
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (!string.IsNullOrEmpty(prefixes[i]) && path.StartsWith(prefixes[i])) return true;
            }
            return false;
        }

        private static void LogExceptionOnce(Exception ex)
        {
            if (!loggedException)
            {
                loggedException = true;
                RFMechanicsModSystem.Api?.Logger?.Warning("[rfmechanics] Exception in GoblinClimbingPatch: {0}", ex);
            }
        }
    }
}
