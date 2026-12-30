using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics
{
    /// <summary>Automatic hunger-driven movement. Extra debt below the existing food
    /// threshold follows deliberate, measured ground travel; idle hunger still has its
    /// ordinary Thew cost. No new health trigger or combat bonus.</summary>
    public class FrenzyBehavior : EntityBehavior
    {
        private const string StatSource = "rf-orc-frenzy";

        private long fastListenerId = -1;
        private double lastElapsedHours = double.NaN;
        private Vec3d? previousPosition;
        private int previousDimension, previousPositionVersion;
        private long previousMs, hurtUntil;
        private bool previousEligible, previousSprint;
        private double previousWalkX, previousWalkZ;
        private readonly EntityControls sampledControls = new();
        internal double LastExertion { get; private set; }

        internal double LastProteinPerHour { get; private set; }

        internal void ExternalMotion() => hurtUntil = entity.World.ElapsedMilliseconds + 1500;
        public override void OnEntityReceiveDamage(DamageSource damageSource, ref float damage)
        {
            if (damage > 0) ExternalMotion();
        }
        public override void OnEntityDeath(DamageSource source)
        {
            previousPosition = null;
            previousEligible = false;
            lastElapsedHours = double.NaN;
            double lastExertion = (LastProteinPerHour = 0.0);
            LastExertion = lastExertion;
            if (entity.World.Side == EnumAppSide.Server)
            {
                ClearStats();
                if (entity.WatchedAttributes.GetLong("rf-orc-frenzy-until", 0L) != 0L)
                {
                    entity.WatchedAttributes.SetLong("rf-orc-frenzy-until", 0L);
                }
            }
        }
        private double SampleExertion(RFMechanicsConfig cfg)
        {
            var p = entity.Pos;
            var controls = (entity as EntityPlayer)?.ServerControls;
            long now = entity.World.ElapsedMilliseconds;
            double seconds = (now - previousMs) / 1000.0;
            bool eligible = entity.Alive && !entity.Teleporting && !entity.IsTeleport && controls != null && controls.TriesToMove && entity.OnGround
                && !entity.CollidedHorizontally && (entity as EntityAgent)?.MountedOn == null && !entity.Swimming
                && !controls.IsFlying && !controls.IsClimbing && !controls.FloorSitting
                && entity.Attributes.GetInt("dmgkb") == 0 && now >= hurtUntil;
            int positionVersion = entity.WatchedAttributes.GetInt("positionVersionNumber");
            double result = previousPosition != null && p.Dimension == previousDimension
                && positionVersion == previousPositionVersion
                ? OrcMetabolismFeedbackRules.Exertion(p.X - previousPosition.X, p.Z - previousPosition.Z,
                    seconds, previousWalkX, previousWalkZ, eligible && previousEligible,
                    controls?.Sprint == true && previousSprint, cfg.FrenzyWalkingDebtMultiplier) : 0;
            previousPosition = p.XYZ; previousDimension = p.Dimension; previousMs = now; previousPositionVersion = positionVersion;
            previousEligible = eligible; previousSprint = controls?.Sprint == true;
            // Compute the intent vector without assuming server physics updated WalkVector.
            sampledControls.FromInt(controls?.ToInt() ?? 0);
            sampledControls.CalcMovementVectors(p, 1);
            previousWalkX = sampledControls.WalkVector.X; previousWalkZ = sampledControls.WalkVector.Z;
            return result;
        }

        // Write-cache of the last values actually pushed via Stats.Set, so ties aren't rewritten.
        private float lastWalkSpeedDelta;
        private float lastJumpBonusDelta;

        private float frenzyLevel;

        private OrcHuntModSystem? hunt;

        internal const string FrenzyUntilKey = "rf-orc-frenzy-until";

        public FrenzyBehavior(Entity entity) : base(entity) { }

        public override string PropertyName() => "rffrenzy";

        internal static float CurrentSpeedBonus(Entity entity)
        {
            return entity.GetBehavior<FrenzyBehavior>()?.frenzyLevel ?? 0f;
        }

        internal static void Trigger(EntityPlayer orc, RFMechanicsConfig cfg, long nowMs)
        {
            if (cfg.EnableFrenzy && orc.Alive)
            {
                long num = orc.WatchedAttributes.GetLong("rf-orc-frenzy-until", 0L);
                long num2 = OrcFrenzyRules.NextUntil(num, nowMs, triggered: true, LingerMs(cfg));
                if (num2 != num)
                {
                    orc.WatchedAttributes.SetLong("rf-orc-frenzy-until", num2);
                }
            }
        }

        private static long LingerMs(RFMechanicsConfig cfg)
        {
            return OrcFrenzyRules.DurationMs(cfg.OrcFrenzyLingerSeconds, 20.0, 600.0);
        }

        public override void Initialize(EntityProperties properties, JsonObject attributes)
        {
            base.Initialize(properties, attributes);
            int millisecondInterval = Math.Clamp(RFMechanicsModSystem.Config?.FrenzyFastTickMs ?? 500, 100, 1000);
            fastListenerId = entity.World.RegisterGameTickListener(FastTick, millisecondInterval);
            if (entity.World.Side == EnumAppSide.Server)
            {
                OrcState.SetBit(entity, 2, value: false);
            }
        }

        public override void OnEntityDespawn(EntityDespawnData despawn)
        {
            if (fastListenerId >= 0)
            {
                entity.World.UnregisterGameTickListener(fastListenerId);
                fastListenerId = -1;
            }
        }

        private void FastTick(float deltaTime)
        {
            if (entity.World.Side != EnumAppSide.Server)
            {
                return;
            }
            double elapsedHours = entity.World.Calendar.ElapsedHours;
            double num = 0.0;
            if (double.IsFinite(elapsedHours))
            {
                if (double.IsFinite(lastElapsedHours))
                {
                    double num2 = elapsedHours - lastElapsedHours;
                    if (double.IsFinite(num2) && num2 > 0.0 && num2 <= 0.05)
                    {
                        num = num2;
                    }
                }
                lastElapsedHours = elapsedHours;
            }
            else
            {
                lastElapsedHours = double.NaN;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            double lastExertion = (LastProteinPerHour = 0.0);
            LastExertion = lastExertion;
            double num4 = ((config == null) ? 0.0 : SampleExertion(config));
            if (config == null || !config.EnableFrenzy || !entity.Alive || !IsOrc())
            {
                ClearStats();
                return;
            }
            EntityBehaviorHunger behavior = entity.GetBehavior<EntityBehaviorHunger>();
            if (behavior == null || behavior.MaxSaturation <= 0f)
            {
                ClearStats();
                return;
            }
            if (config.EnableOrcBloodFrenzy)
            {
                BloodTick(config, behavior, deltaTime);
                return;
            }
            if (behavior.ProteinLevel <= 0f)
            {
                ClearStats();
                return;
            }
            float num5 = behavior.Saturation / behavior.MaxSaturation;
            float num6 = (float)OrcMetabolismFeedbackRules.Finite(config.FrenzySatietyGate, 0.25, 0.01, 1.0);
            if (num5 >= num6)
            {
                ClearStats();
                return;
            }
            float curveMult = ComputeCurveMult(num5, config);
            if (num5 < (float)config.FrenzyDebtSatietyThreshold && num > 0.0)
            {
                LastExertion = num4;
                LastProteinPerHour = OrcMetabolismFeedbackRules.ProteinCost(config.FrenzyProteinPerGameHour, 1.0, num4);
                float num7 = (float)(LastProteinPerHour * num * (double)behavior.MaxSaturation);
                if (num7 > 0f)
                {
                    behavior.ProteinLevel = Math.Max(0f, behavior.ProteinLevel - num7);
                    behavior.UpdateNutrientHealthBoost();
                }
            }
            ApplyStats(config, curveMult);
        }

        /// <summary>Write-threshold-gated: curveMult recomputes every fast tick, so an unconditional Stats.Set every tick would spam WatchedAttributes dirty/sync.</summary>
        private void ApplyStats(RFMechanicsConfig cfg, float curveMult)
        {
            float num = (float)OrcMetabolismFeedbackRules.Finite(cfg.FrenzyResponseWriteThreshold, 0.0025, 0.0001, 0.02);
            float num2 = (float)cfg.FrenzyMaxSpeedBonus * curveMult;
            float num3 = (float)cfg.FrenzyMaxJumpBonus * curveMult;
            if (Math.Abs(num2 - lastWalkSpeedDelta) > num)
            {
                entity.Stats.Set("walkspeed", "rf-orc-frenzy", num2);
                lastWalkSpeedDelta = num2;
                OrcHuntModSystem.ClampPursuitSpeed(entity, cfg, num2);
            }
            if (Math.Abs(num3 - lastJumpBonusDelta) > num)
            {
                entity.Stats.Set("jumpHeightMul", "rf-orc-frenzy", num3);
                lastJumpBonusDelta = num3;
            }
            frenzyLevel = lastWalkSpeedDelta;
            if (entity.World.Side == EnumAppSide.Server)
            {
                OrcState.SetBit(entity, 2, lastWalkSpeedDelta > 0f);
            }
        }

        private void BloodTick(RFMechanicsConfig cfg, EntityBehaviorHunger hunger, float deltaTime)
        {
            if (!(entity is EntityPlayer entityPlayer))
            {
                return;
            }
            long nowMs = OrcState.NowMs;
            long num = entity.WatchedAttributes.GetLong("rf-orc-frenzy-until", 0L);
            if (hunt == null)
            {
                hunt = entity.Api.ModLoader.GetModSystem<OrcHuntModSystem>();
            }
            bool bloodNear = hunt != null && hunt.BloodWithin(entityPlayer, OrcFrenzyRules.Finite(cfg.OrcFrenzyBloodRange, 16.0, 0.0, 64.0));
            long num2 = OrcFrenzyRules.NextUntil(num, nowMs, OrcFrenzyRules.Starts(dealtDamage: false, bloodNear), LingerMs(cfg));
            if (num2 != num)
            {
                entity.WatchedAttributes.SetLong("rf-orc-frenzy-until", num2);
            }
            bool flag = OrcFrenzyRules.Active(num2, nowMs);
            EntityControls serverControls = entityPlayer.ServerControls;
            bool flag2 = serverControls != null && serverControls.Sprint && serverControls.TriesToMove && entity.OnGround && !entity.Swimming && !serverControls.IsFlying && !serverControls.IsClimbing && entityPlayer.MountedOn == null;
            float num3 = (float)OrcFrenzyRules.SprintBonus(flag, flag2, cfg.FrenzyMaxSpeedBonus);
            double num4 = OrcFrenzyRules.SatietyCost(cfg.OrcFrenzySatietyPerSecond, deltaTime, flag & flag2);
            if (num4 > 0.0)
            {
                hunger.Saturation = (float)OrcFrenzyRules.SaturationAfter(hunger.Saturation, num4);
            }
            if (num3 != lastWalkSpeedDelta)
            {
                if (num3 > 0f)
                {
                    entity.Stats.Set("walkspeed", "rf-orc-frenzy", num3);
                }
                else
                {
                    entity.Stats.Remove("walkspeed", "rf-orc-frenzy");
                }
                lastWalkSpeedDelta = num3;
            }
            if (lastJumpBonusDelta != 0f)
            {
                entity.Stats.Remove("jumpHeightMul", "rf-orc-frenzy");
                lastJumpBonusDelta = 0f;
            }
            frenzyLevel = (flag ? ((float)OrcFrenzyRules.SprintBonus(active: true, sprintingOnGround: true, cfg.FrenzyMaxSpeedBonus)) : 0f);
            OrcState.SetBit(entity, 2, flag);
        }

        private void ClearStats()
        {
            previousEligible = false;
            if (lastWalkSpeedDelta != 0f)
            {
                entity.Stats.Remove("walkspeed", "rf-orc-frenzy");
                lastWalkSpeedDelta = 0f;
            }
            if (lastJumpBonusDelta != 0f)
            {
                entity.Stats.Remove("jumpHeightMul", "rf-orc-frenzy");
                lastJumpBonusDelta = 0f;
            }
            frenzyLevel = 0f;
            if (entity.World.Side == EnumAppSide.Server)
            {
                OrcState.SetBit(entity, 2, value: false);
            }
        }

        /// <summary>Public static so /rfthew dump reports the exact ramp value FastTick is using.</summary>
        public static float ComputeCurveMult(float satFrac, RFMechanicsConfig cfg)
        {
            return (float)OrcMetabolismFeedbackRules.Curve(satFrac, cfg.FrenzySatietyGate, cfg.FrenzyResponseExponent);
        }

        private bool IsOrc()
        {
            var cfg = RFMechanicsModSystem.Config;
            if (cfg == null) return false;
            if (entity is not EntityPlayer player) return false;

            IPlayer? iplayer = player.World.PlayerByUid(player.PlayerUID);
            return RaceTraits.HasTrait(iplayer, cfg.OrcTraitCode);
        }
    }
}
