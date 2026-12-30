using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

namespace rfmechanics
{
    /// <summary>
    /// Orc Band state machine (Lean/Standard/Bulky) driven by ThewBehavior's Thew via hysteresis,
    /// for stats only. entitySize is a separate, continuous function of Thew (see
    /// ComputeTargetSize) rate-capped by SizeChangeRatePerSecond -- it no longer snaps or lerps
    /// on a band cross, and BandSizes now serves only as the anchor points for that map.
    /// Kept as its own behavior rather than folded into ThewBehavior: Thew is hidden resource
    /// math, Bands are a visible state machine owning stats; ThewBehavior reads CurrentBand back
    /// for its own gain multiplier (see ThewBehavior.OnGameTick).
    /// </summary>
    public class BandBehavior : EntityBehavior
    {
        public enum Band { Lean = 0, Standard = 1, Bulky = 2 }

        private const string BandAttributeKey = "rf-orc-band";
        private const string ActiveKey = "rf-orc-band-active";
        private const string StatSource = "rf-orc-band";

        private const string RendSeenKey = "rf-orc-band-rend-seen";

        public const string OnlineMsKey = "rf-orc-bulky-online-ms";

        public const string RendAtKey = "rf-orc-rend-at";

        private float accum;

        private long lastGrowlMs;

        /// <summary>The entitySize value StepSizeTowardTarget itself last wrote (NaN if not yet
        /// active this load) -- SelfHealEntitySize compares the live attribute against this, not
        /// against the final Thew target, since during an ordinary glide the two legitimately
        /// differ for minutes at a time.</summary>
        private float lastKnownSize = float.NaN;

        /// <summary>Internally-tracked continuous size, stepped every tick regardless of whether
        /// it's been flushed to WatchedAttributes yet -- decoupled from lastKnownSize (the last
        /// value actually written) so the rate cap keeps real-time accuracy while writes stay
        /// quantized to EntitySizeWriteThreshold.</summary>
        private float pendingSize = float.NaN;

        private float targetSize = 1f;

        private bool lastBiggest;

        public float TargetSize => targetSize;

        public BandBehavior(Entity entity) : base(entity) { }

        public override void Initialize(EntityProperties properties, JsonObject attributes)
        {
            base.Initialize(properties, attributes);
            entity.Stats.Remove("bluntDamageFactor", "rf-orc-band");
            entity.Stats.Remove("crushingDamageFactor", "rf-orc-band");
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null)
            {
                SetBandTarget(CurrentBand, config);
            }
            if (entity.World.Side == EnumAppSide.Server)
            {
                entity.Attributes.RemoveAttribute("rf-orc-thew");
                entity.Attributes.RemoveAttribute("rf-orc-thew-initialized");
                entity.Attributes.RemoveAttribute("rf-orc-burn-debt");
                entity.Attributes.RemoveAttribute("rf-orc-frenzy-debt");
                entity.Attributes.RemoveAttribute("rf-orc-last-food-category");
                entity.WatchedAttributes.RemoveAttribute("rf-orc-loss-rate");
            }
        }

        public override string PropertyName() => "rfband";

        private void MirrorBand()
        {
            int num = entity.Attributes.GetInt("rf-orc-band");
            if (entity.WatchedAttributes.GetInt("rf-orc-band", -1) != num)
            {
                entity.WatchedAttributes.SetInt("rf-orc-band", num);
            }
        }

        public Band CurrentBand
        {
            get
            {
                return (Band)entity.Attributes.GetInt("rf-orc-band");
            }
            private set
            {
                entity.Attributes.SetInt("rf-orc-band", (int)value);
                MirrorBand();
            }
        }

        public override void OnGameTick(float deltaTime)
        {
            if (entity.World.Side != EnumAppSide.Server)
            {
                return;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null || !config.EnableBands)
            {
                return;
            }
            bool flag = IsOrc();
            if (flag)
            {
                bool flag2 = IsBiggest(config);
                if (flag2 != lastBiggest)
                {
                    lastBiggest = flag2;
                    if (entity.Attributes.GetBool("rf-orc-band-active"))
                    {
                        ApplyBandStats(CurrentBand, config);
                    }
                }
                SetBandTarget(CurrentBand, config);
                StepSizeTowardTarget(config, deltaTime);
            }
            accum += deltaTime;
            if (accum < (float)config.BandTickInterval)
            {
                return;
            }
            long elapsedMs = (long)(accum * 1000f);
            accum = 0f;
            bool flag3 = entity.Attributes.GetBool("rf-orc-band-active");
            if (!flag)
            {
                if (flag3)
                {
                    ClearBandStats();
                    entity.Attributes.SetBool("rf-orc-band-active", value: false);
                    entity.WatchedAttributes.RemoveAttribute("rf-orc-band");
                    lastKnownSize = float.NaN;
                    pendingSize = float.NaN;
                }
                return;
            }
            EntityBehaviorHunger behavior = entity.GetBehavior<EntityBehaviorHunger>();
            if (behavior == null)
            {
                return;
            }
            float proteinFrac = ((behavior.MaxSaturation > 0f) ? (behavior.ProteinLevel / behavior.MaxSaturation) : 0f);
            OrcBandInput orcBandInput = (config.EnableOrcRendBands ? BuildRendInput(config, proteinFrac, elapsedMs) : null);
            if (!flag3)
            {
                Band b = (CurrentBand = ((orcBandInput != null) ? ((Band)OrcBandRules.OnLoad(orcBandInput, (int)CurrentBand)) : ClassifyFresh(proteinFrac, config)));
                entity.Attributes.SetBool("rf-orc-band-active", value: true);
                ApplyBandStats(b, config);
                SetBandTarget(b, config);
                return;
            }
            Band band2 = ((orcBandInput != null) ? ((Band)OrcBandRules.Resolve(orcBandInput, (int)CurrentBand)) : EvaluateBand(proteinFrac, CurrentBand, config));
            if (band2 != CurrentBand)
            {
                CurrentBand = band2;
                ApplyBandStats(band2, config);
                SetBandTarget(band2, config);
            }
            else
            {
                MirrorBand();
            }
            if (orcBandInput != null)
            {
                GrowlIfDue(config, orcBandInput);
            }
            SelfHealEntitySize(config);
        }

        private OrcBandInput BuildRendInput(RFMechanicsConfig cfg, float proteinFrac, long elapsedMs)
        {
            long rendAt = entity.WatchedAttributes.GetLong("rf-orc-rend-at", 0L);
            long num = entity.Attributes.GetLong("rf-orc-band-rend-seen", 0L);
            long num2 = OrcBandRules.AdvanceOnline(entity.WatchedAttributes.GetLong("rf-orc-bulky-online-ms", 0L), rendAt, num, elapsedMs, out var newSeen);
            if (newSeen != num)
            {
                entity.Attributes.SetLong("rf-orc-band-rend-seen", newSeen);
            }
            entity.WatchedAttributes.SetLong("rf-orc-bulky-online-ms", num2);
            return new OrcBandInput
            {
                Protein = proteinFrac,
                UpLeanToStandard = cfg.BandUpThresholds.LeanToStandard,
                UpStandardToBulky = cfg.BandUpThresholds.StandardToBulky,
                DownLeanToStandard = cfg.BandDownThresholds.LeanToStandard,
                DownStandardToBulky = cfg.BandDownThresholds.StandardToBulky,
                RendAt = rendAt,
                OnlineMs = num2,
                FadeMs = OrcBandRules.FadeMs(cfg.OrcBulkyFadeOnlineHours)
            };
        }

        private void GrowlIfDue(RFMechanicsConfig cfg, OrcBandInput rend)
        {
            long nowMs = OrcState.NowMs;
            long warnMs = (long)(Math.Max(0.0, cfg.OrcBandDropWarnMinutes) * 60000.0);
            long cooldownMs = (long)(Math.Max(0.0, cfg.OrcStomachGrowlCooldownSeconds) * 1000.0);
            if (OrcBandRules.GrowlDue(rend, (int)CurrentBand, warnMs, cfg.OrcBandGrowlProteinMargin, nowMs, lastGrowlMs, cooldownMs))
            {
                lastGrowlMs = nowMs;
                OrcBandGrowl.Play(entity, cfg);
            }
        }

        /// <summary>Testing hook for /rfthew setband -- forces a band directly, bypassing
        /// hysteresis. Does not touch entitySize: size tracks Thew, not band, so forcing a band
        /// has no direct size effect (see ComputeTargetSize).</summary>
        public void ForceBand(Band band)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null)
            {
                if (config.EnableOrcRendBands && band == Band.Bulky && entity.WatchedAttributes.GetLong("rf-orc-bulky-online-ms", 0L) >= OrcBandRules.FadeMs(config.OrcBulkyFadeOnlineHours))
                {
                    entity.WatchedAttributes.SetLong("rf-orc-bulky-online-ms", 0L);
                }
                CurrentBand = band;
                entity.Attributes.SetBool("rf-orc-band-active", value: true);
                ApplyBandStats(band, config);
                SetBandTarget(band, config);
                SnapSize();
            }
        }

        private bool IsBiggest(RFMechanicsConfig cfg)
        {
            if (cfg.EnableOrcBiggest)
            {
                return entity.WatchedAttributes.GetBool("rf-orc-biggest");
            }
            return false;
        }

        private void SetBandTarget(Band b, RFMechanicsConfig cfg)
        {
            bool biggest = IsBiggest(cfg);
            OrcBandTriple bandSizes = cfg.BandSizes;
            targetSize = (float)OrcBiggestRules.TargetSize((int)b, biggest, bandSizes.Lean, bandSizes.Standard, bandSizes.Bulky, cfg.OrcBiggestSize);
        }

        public void SnapSize()
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null && entity.World.Side == EnumAppSide.Server && IsOrc())
            {
                SetBandTarget(CurrentBand, config);
                pendingSize = targetSize;
                WriteQuantizedSize(config);
            }
        }

        private static Band ClassifyFresh(float proteinFrac, RFMechanicsConfig cfg)
        {
            if (proteinFrac >= (float)cfg.BandUpThresholds.StandardToBulky)
            {
                return Band.Bulky;
            }
            if (proteinFrac >= (float)cfg.BandUpThresholds.LeanToStandard)
            {
                return Band.Standard;
            }
            return Band.Lean;
        }

        /// <summary>Loops the single-step check up to 2 times (bounded: only 3 bands) instead of
        /// checking one adjacent transition -- Frenzy can spend Thew fast enough to cross more
        /// than one band boundary within a single 6s tick.</summary>
        private static Band EvaluateBand(float proteinFrac, Band current, RFMechanicsConfig cfg)
        {
            for (int i = 0; i < 2; i++)
            {
                Band band = EvaluateAdjacent(proteinFrac, current, cfg);
                if (band == current)
                {
                    return current;
                }
                current = band;
            }
            return current;
        }

        private static Band EvaluateAdjacent(float proteinFrac, Band current, RFMechanicsConfig cfg)
        {
            switch (current)
            {
            case Band.Lean:
                if (!(proteinFrac >= (float)cfg.BandUpThresholds.LeanToStandard))
                {
                    return Band.Lean;
                }
                return Band.Standard;
            case Band.Standard:
                if (proteinFrac >= (float)cfg.BandUpThresholds.StandardToBulky)
                {
                    return Band.Bulky;
                }
                if (proteinFrac < (float)cfg.BandDownThresholds.LeanToStandard)
                {
                    return Band.Lean;
                }
                return Band.Standard;
            case Band.Bulky:
                if (!(proteinFrac < (float)cfg.BandDownThresholds.StandardToBulky))
                {
                    return Band.Bulky;
                }
                return Band.Standard;
            default:
                return Band.Lean;
            }
        }

        /// <summary>Every stat category is written every call (0 = no bonus) rather than
        /// conditionally added/removed, so a fresh Set() cleanly replaces the prior band's value.</summary>
        private void ApplyBandStats(Band b, RFMechanicsConfig cfg)
        {
            entity.Stats.Set("hungerrate", "rf-orc-band", (float)Pick(cfg.HungerRateMult, b) - 1f);
            entity.Stats.Set("walkspeed", "rf-orc-band", (float)Pick(cfg.WalkSpeedDelta, b));
            entity.Stats.Set("animalSeekingRange", "rf-orc-band", (float)Pick(cfg.AnimalSeekingRangeDelta, b));
            entity.Stats.Set("meleeWeaponsDamage", "rf-orc-band", (b == Band.Bulky) ? ((float)cfg.BulkyMeleeDamageBonus) : 0f);
            entity.Stats.Set("armorWalkSpeedAffectedness", "rf-orc-band", (b == Band.Bulky) ? ((float)cfg.BulkyArmorWalkSpeedAffectednessDelta) : 0f);
            bool flag = b == Band.Bulky && IsBiggest(cfg);
            entity.Stats.Set("maxhealthExtraPoints", "rf-orc-band", (float)Pick(cfg.MaxHpExtraPoints, b) + (flag ? ((float)cfg.OrcBiggestMaxHpExtraPoints) : 0f));
            entity.Stats.Set("sprintSpeed", "rf-orc-band", flag ? ((float)cfg.OrcBiggestSprintSpeedDelta) : 0f);
            entity.Stats.Set("rangedWeaponsAcc", "rf-orc-band", (float)Pick(cfg.RangedAccDelta, b));
            entity.Stats.Set("jumpHeightMul", "rf-orc-band", (float)Pick(cfg.JumpHeightMulDelta, b));
            entity.GetBehavior<EntityBehaviorHealth>()?.UpdateMaxHealth();
        }

        private void ClearBandStats()
        {
            entity.Stats.Remove("hungerrate", "rf-orc-band");
            entity.Stats.Remove("walkspeed", "rf-orc-band");
            entity.Stats.Remove("animalSeekingRange", "rf-orc-band");
            entity.Stats.Remove("meleeWeaponsDamage", "rf-orc-band");
            entity.Stats.Remove("armorWalkSpeedAffectedness", "rf-orc-band");
            entity.Stats.Remove("maxhealthExtraPoints", "rf-orc-band");
            entity.Stats.Remove("sprintSpeed", "rf-orc-band");
            entity.Stats.Remove("rangedWeaponsAcc", "rf-orc-band");
            entity.Stats.Remove("jumpHeightMul", "rf-orc-band");
            entity.GetBehavior<EntityBehaviorHealth>()?.UpdateMaxHealth();
        }

        /// <summary>Moves entitySize toward its Thew-derived target, rate-capped by
        /// SizeChangeRatePerSecond. pendingSize steps every tick but only flushes to
        /// WatchedAttributes -- each flush costs a client mesh rebuild via PlayerModelLib -- once
        /// it crosses an EntitySizeWriteThreshold grid line; gating on delta-from-written instead
        /// was rejected because under ordinary drift the rate cap already outpaces the target's
        /// own per-tick movement, so that gate never engages.</summary>
        private void StepSizeTowardTarget(RFMechanicsConfig cfg, float deltaTime)
        {
            if (float.IsNaN(pendingSize))
            {
                pendingSize = entity.WatchedAttributes.GetFloat("entitySize", 1f);
            }
            float num = (float)cfg.SizeChangeRatePerSecond * deltaTime;
            float value = targetSize - pendingSize;
            pendingSize = ((Math.Abs(value) <= num) ? targetSize : (pendingSize + (float)Math.Sign(value) * num));
            WriteQuantizedSize(cfg);
        }

        private void WriteQuantizedSize(RFMechanicsConfig cfg)
        {
            float num = entity.WatchedAttributes.GetFloat("entitySize", 1f);
            float num2 = (float)cfg.EntitySizeWriteThreshold;
            float num3 = (float)(Math.Round(pendingSize / num2) * (double)num2);
            if (num3 != num)
            {
                entity.WatchedAttributes.SetFloat("entitySize", num3);
                RFMechanicsModSystem.TryUpdatePmlEntityProperties(entity, out string _);
                lastKnownSize = num3;
            }
        }

        /// <summary>Snaps entitySize instantly to its current Thew-derived target if it drifts
        /// from what StepSizeTowardTarget itself last wrote -- e.g. a live race swap or the
        /// character-creation UI resetting/overwriting it. Comparing against lastKnownSize (not
        /// the target directly) is load-bearing: during an ordinary Thew-driven glide, actual size
        /// legitimately sits far from the final target for minutes at a time, and that is not drift.</summary>
        private void SelfHealEntitySize(RFMechanicsConfig cfg)
        {
            if (!float.IsNaN(lastKnownSize))
            {
                float num = entity.WatchedAttributes.GetFloat("entitySize", 1f);
                if (!(Math.Abs(num - lastKnownSize) <= 0.001f))
                {
                    float num2 = (float)cfg.EntitySizeWriteThreshold;
                    float num3 = (float)(Math.Round(targetSize / num2) * (double)num2);
                    entity.WatchedAttributes.SetFloat("entitySize", num3);
                    lastKnownSize = num3;
                    pendingSize = num3;
                    RFMechanicsModSystem.TryUpdatePmlEntityProperties(entity, out string message);
                    entity.World.Api.Logger.Warning("[rfmechanics] BandBehavior self-healed entitySize for entity {0}: {1:F3} -> {2:F3} ({3})", entity.EntityId, num, num3, message);
                }
            }
        }

        private bool IsOrc()
        {
            var cfg = RFMechanicsModSystem.Config;
            if (cfg == null) return false;
            if (entity is not EntityPlayer player) return false;

            IPlayer? iplayer = player.World.PlayerByUid(player.PlayerUID);
            return RaceTraits.HasTrait(iplayer, cfg.OrcTraitCode);
        }

        public static double Pick(OrcBandTriple t, Band b) => b switch
        {
            Band.Lean => t.Lean,
            Band.Standard => t.Standard,
            Band.Bulky => t.Bulky,
            _ => t.Lean
        };
    }
}
