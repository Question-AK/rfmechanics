using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;
using Vintagestory.API.Datastructures;

namespace rfmechanics
{
    /// <summary>
    /// Burn-to-Survive: an orc above BurnThewFloor heals via a cubic curve with no activation
    /// threshold (see FastTick), Thew-gated not band-gated. Healing incurs BurnDebt rather than
    /// spending Thew directly (see ThewBehavior.BurnDebt) -- Thew only gates whether burn can
    /// run at all. Deliberately stacks with vanilla's saturation-throttled regen -- a starving
    /// orc near death still burns.
    /// Owns a *temporary* fast tick listener (BurnFastTickMs), registered only while burn
    /// conditions hold rather than running unconditionally every tick like ThewBehavior/
    /// BandBehavior; see BurnActivationHealthFracGap's doc comment for the entry/exit gate.
    /// Attached via seraph-thew.json after the vanilla "health" behavior, so
    /// EntityBehaviorHealth has already applied the hit by the time this behavior's own
    /// OnEntityReceiveDamage override runs.
    /// </summary>
    public class BurnBehavior : EntityBehavior
    {

        private float accum;
        private long fastListenerId = -1;
        private bool burning;
        private float healedForNotice;
        private bool noticeSent;

        public BurnBehavior(Entity entity) : base(entity) { }

        public override string PropertyName() => "rfburn";

        public override void Initialize(EntityProperties properties, JsonObject attributes)
        {
            base.Initialize(properties, attributes);
            if (entity.World.Side == EnumAppSide.Server)
            {
                OrcState.SetBit(entity, 1, value: false);
            }
        }

        public bool Burning => burning;

        public override void OnGameTick(float deltaTime)
        {
            if (entity.World.Side != EnumAppSide.Server) return;

            var cfg = RFMechanicsModSystem.Config;

            accum += deltaTime;
            if (accum < (float)(cfg?.BurnSlowTickInterval ?? 6.0)) return;
            accum = 0f;

            Evaluate();
        }

        public override void OnEntityReceiveDamage(DamageSource damageSource, ref float damage)
        {
            base.OnEntityReceiveDamage(damageSource, ref damage);
            if (entity.World.Side == EnumAppSide.Server)
            {
                if (damage > 0f && IsOrc())
                {
                    OrcPvpHitMark.Record(entity, damageSource, damage);
                }
                Evaluate();
            }
        }

        public override void OnEntityDeath(DamageSource damageSourceForDeath)
        {
            StopBurn();
        }

        public override void OnEntityDespawn(EntityDespawnData despawn)
        {
            StopBurn();
        }

        /// <summary>Idempotent -- re-entering while already burning, or exiting while already stopped, are both no-ops.</summary>
        private void Evaluate()
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null || !Enabled(config) || !entity.Alive || !IsOrc())
            {
                if (burning)
                {
                    StopBurn();
                }
                return;
            }
            EntityBehaviorHealth behavior = entity.GetBehavior<EntityBehaviorHealth>();
            EntityBehaviorHunger behavior2 = entity.GetBehavior<EntityBehaviorHunger>();
            if (behavior == null || behavior2 == null || behavior.MaxHealth <= 0f || behavior2.MaxSaturation <= 0f)
            {
                if (burning)
                {
                    StopBurn();
                }
                return;
            }
            float num = behavior.Health / behavior.MaxHealth;
            bool flag = ((!config.EnableOrcLowHealthHeal) ? (num < (float)config.BurnHealthFracStart && behavior2.ProteinLevel / behavior2.MaxSaturation > (float)config.BurnProteinFloor) : OrcHealRules.ShouldHeal(num, behavior2.Saturation, IsBlooded(), config.OrcHealStopFrac));
            if (flag && !burning)
            {
                StartBurn();
            }
            else if (!flag && burning)
            {
                StopBurn();
            }
        }

        private void StartBurn()
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null)
            {
                burning = true;
                healedForNotice = 0f;
                noticeSent = false;
                fastListenerId = entity.World.RegisterGameTickListener(FastTick, config.BurnFastTickMs);
                if (entity.World.Side == EnumAppSide.Server)
                {
                    OrcState.SetBit(entity, 1, value: true);
                }
            }
        }

        private void StopBurn()
        {
            if (fastListenerId >= 0)
            {
                entity.World.UnregisterGameTickListener(fastListenerId);
                fastListenerId = -1L;
            }
            burning = false;
            if (entity.World.Side == EnumAppSide.Server)
            {
                OrcState.SetBit(entity, 1, value: false);
            }
        }

        private void FastTick(float deltaTime)
        {
            if (entity.World.Side != EnumAppSide.Server)
            {
                StopBurn();
                return;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null || !Enabled(config) || !entity.Alive)
            {
                StopBurn();
                return;
            }
            EntityBehaviorHealth behavior = entity.GetBehavior<EntityBehaviorHealth>();
            EntityBehaviorHunger behavior2 = entity.GetBehavior<EntityBehaviorHunger>();
            if (behavior == null || behavior2 == null || behavior.MaxHealth <= 0f || behavior2.MaxSaturation <= 0f)
            {
                StopBurn();
                return;
            }
            if (config.EnableOrcLowHealthHeal)
            {
                HealTick(config, behavior, behavior2, deltaTime);
                return;
            }
            if (behavior2.ProteinLevel / behavior2.MaxSaturation <= (float)config.BurnProteinFloor)
            {
                StopBurn();
                return;
            }
            float num = behavior.Health / behavior.MaxHealth;
            float num2 = (float)Math.Pow(Math.Max(0.0, 1.0 - (double)num), config.BurnCurveExponent);
            float num3 = (float)config.BurnMaxHealPerSecond * num2 * deltaTime;
            float num4 = num3 * (float)config.BurnProteinPerHp * behavior2.MaxSaturation;
            behavior2.ProteinLevel = Math.Max(0f, behavior2.ProteinLevel - num4);
            behavior2.UpdateNutrientHealthBoost();
            float health = behavior.Health;
            behavior.Health = Math.Min(behavior.Health + num3, behavior.MaxHealth);
            NoteHealed(behavior.Health - health);
            if (behavior.Health / behavior.MaxHealth >= (float)config.BurnHealthFracStart)
            {
                StopBurn();
            }
        }

        private void HealTick(RFMechanicsConfig cfg, EntityBehaviorHealth healthBhv, EntityBehaviorHunger hunger, float deltaTime)
        {
            bool blooded = IsBlooded();
            double hp = OrcHealRules.HealAmount(OrcHealRules.RatePerSecond(healthBhv.Health / healthBhv.MaxHealth, cfg.OrcHealStopFrac, cfg.BurnMaxHealPerSecond, cfg.BurnCurveExponent, blooded, cfg.OrcBloodedRegenHpPerSecond, OrcPvpHitMark.InWindow(entity, cfg), cfg.OrcHealPvpRateMul, GoblinFester.HealFactor(entity, cfg)), deltaTime, healthBhv.Health, healthBhv.MaxHealth, OrcHealRules.CapFrac(blooded, cfg.OrcHealStopFrac));
            hp = OrcHealRules.AffordableHp(hp, hunger.Saturation, cfg.OrcHealSatietyPerHp, hunger.MaxSaturation);
            if (hp > 0.0)
            {
                double cost = OrcHealRules.SatietyCost(hp, cfg.OrcHealSatietyPerHp, hunger.MaxSaturation);
                hunger.Saturation = (float)OrcHealRules.RemainingSatiety(hunger.Saturation, cost);
                float health = healthBhv.Health;
                healthBhv.Health = Math.Min(healthBhv.Health + (float)hp, healthBhv.MaxHealth);
                NoteHealed(healthBhv.Health - health);
            }
            if (!OrcHealRules.ShouldHeal(healthBhv.Health / healthBhv.MaxHealth, hunger.Saturation, blooded, cfg.OrcHealStopFrac))
            {
                StopBurn();
            }
        }

        private void NoteHealed(float healed)
        {
            healedForNotice += Math.Max(0f, healed);
            if (!noticeSent && healedForNotice >= 0.1f)
            {
                noticeSent = true;
                RaceFeedbackModSystem.Send(entity, "burn");
            }
        }

        private static bool Enabled(RFMechanicsConfig cfg)
        {
            if (!cfg.EnableOrcLowHealthHeal)
            {
                return cfg.EnableBurn;
            }
            return true;
        }

        private bool IsBlooded()
        {
            return (entity.WatchedAttributes.GetInt("rf-orc-state") & 4) != 0;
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
