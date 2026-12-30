using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace rfmechanics;

/// <summary>
/// Configuration for the RF Mechanics mod.
/// Loaded from rfmechanics.json in the ModConfig folder.
/// </summary>
public class RFMechanicsConfig
{
    // Racial feedback prototype: new settings leave legacy saved tuning intact.
    public bool EnableRacialFeedback { get; set; } = true;
    public double FrenzyResponseExponent { get; set; } = 1.5;
    public double FrenzyResponseWriteThreshold { get; set; } = 0.0025;
    public double FrenzyWalkingDebtMultiplier { get; set; } = 0.35;

    // Local hunting trial; separate names leave older saved smell tuning untouched.
    public bool EnableOrcHunting { get; set; } = true;
    public double OrcFocusRecoverySeconds { get; set; } = 2;
    public double OrcFocusFadeSeconds { get; set; } = 6;
    public double OrcFocusVisionRecoverySeconds { get; set; } = 1;
    public double OrcFocusMaximumDarkness { get; set; } = 0.90;
    public double OrcSlowFocusLevel { get; set; } = 0.35;
    public double OrcSlowFocusMaxSpeed { get; set; } = 1.5;
    public int OrcSmellSourceLimit { get; set; } = 12;
    public double OrcDeepFocusSeconds { get; set; } = 4;
    public double OrcDeepRange { get; set; } = 64;
    public double OrcPassiveRange { get; set; } = 20;
    public double OrcWhiffIntervalSeconds { get; set; } = 4;
    public double OrcWhiffDurationSeconds { get; set; } = 0.65;
    public double OrcBloodRange { get; set; } = 40;
    public bool OrcTargetSwimmingBreaksBlood { get; set; } = true;
    public double OrcPursuitRampSeconds { get; set; } = 6;
    public double OrcPursuitMaxSpeedBonus { get; set; } = 0.20;
    public double OrcPursuitGraceSeconds { get; set; } = 2;
    public double OrcPursuitDecaySeconds { get; set; } = 3;
    public double OrcPursuitDirectionCosine { get; set; } = 0.35;
    public double OrcHuntCombinedSpeedBonusCap { get; set; } = 0.35;
    // First movement-cue prototype; client presentation settings, server also gates activation.
    public bool EnableElfWatchfulness { get; set; } = true;
    public double WatchfulnessRadius { get; set; } = 40;
    public double WatchfulnessCooldownMinimumSeconds { get; set; } = 5;
    public double WatchfulnessCooldownMaximumSeconds { get; set; } = 15;
    public double WatchfulnessMinimumSpeed { get; set; } = 0.2;
    public bool WatchfulnessDiagnostics { get; set; } = false;
    public double WatchfulnessObservationSeconds { get; set; } = 3.0;
    /// <summary>Default trait code for the dwarf race. Loaded from config so it is trivially changeable.</summary>
    public string DwarfTraitCode { get; set; } = "rf-dwarf-positive";

    public bool EnableDwarfStonebrace { get; set; } = true;
    public double DwarfStonebraceMovementFactor { get; set; } = 0.50;

    public double DwarfStonebraceBase { get; set; } = 0.15;

    public double DwarfStonebraceEnclosureWeight { get; set; } = 0.15;

    public double DwarfStonebraceDepthWeight { get; set; } = 0.3;

    public int DwarfStonebraceFullDepthBlocks { get; set; } = 64;

    public double DwarfStonebracePlacedStoneWeight { get; set; } = 0.5;
    public double DwarfStonebraceMaximumDamageReduction { get; set; } = 0.60;
    public double DwarfStonebraceReleaseFadeSeconds { get; set; } = 2.0;
    public int DwarfStonebraceEnvironmentIntervalMilliseconds { get; set; } = 250;
    public int DwarfStonebraceSunlightThreshold { get; set; } = 16;
    public int DwarfStonebraceEnclosureScanDistance { get; set; } = 4;
    public string[] DwarfStonebraceStoneCodePrefixes { get; set; } = new[] { "rock-", "crackedrock-", "meteorite-", "stalagsection-" };

    public bool DwarfStonebraceFeedbackEnabled { get; set; } = true;

    public double DwarfStonebraceVignetteMaxAlpha { get; set; } = 0.35;

    public bool EnableDwarfSureFoot { get; set; } = true;

    public int DwarfSureFootMinDrop { get; set; } = 2;

    public bool EnableElfCardinalSense { get; set; }

    public double ElfSenseTargetX { get; set; }

    public double ElfSenseTargetZ { get; set; }

    public double ElfSenseHideRadius { get; set; } = 3.0;

    /// <summary>Weight for the depth component of the mining speed bonus.</summary>
    public double MiningDepthWeight { get; set; } = 1.0;

    /// <summary>Weight for the altitude component of the mining speed bonus.</summary>
    public double MiningAltitudeWeight { get; set; } = 0.6;

    /// <summary>Maximum total bonus from the depth/altitude curve. Clamped to this value.</summary>
    public double MiningBonusCap { get; set; } = 1.0;

    /// <summary>Master toggle for the mining speed curve.</summary>
    public bool EnableMiningCurve { get; set; } = true;

    /// <summary>Depth fraction threshold for the ore yield curve. Below this depthFrac, bonus is 0.</summary>
    public double OreThreshold { get; set; } = 0.4;

    /// <summary>Maximum ore bonus multiplier applied at maximum depth fraction.</summary>
    public double OreCeiling { get; set; }

    /// <summary>Master toggle for the ore yield curve.</summary>
    public bool EnableOreCurve { get; set; } = true;

    // â”€â”€ Phase 3: Climb cost â”€â”€

    /// <summary>Scales climbUpSpeed/climbDownSpeed by (1 + ClimbSpeedFactor); negative slows the
    /// dwarf. LANDMINE: vanilla field names are inverted -- Sneak (descend) reads climbUpSpeed, Jump (ascend) reads climbDownSpeed.</summary>
    public double ClimbSpeedFactor { get; set; } = -0.2;

    /// <summary>Flat satiety cost per second of climbing (ascent only). 2.4 = vanilla sprint surcharge at 30 TPS, i.e. sprint parity.</summary>
    public double ClimbSaturationPerSecond { get; set; } = 2.4;

    /// <summary>Master toggle for the climb speed curve.</summary>
    public bool EnableClimbSpeed { get; set; } = true;

    /// <summary>Master toggle for the climb saturation drain.</summary>
    public bool EnableClimbSaturation { get; set; } = true;

    /// <summary>Batch interval, in seconds, for flushing banked climb time into a satiety
    /// drain. ClimbSaturationPatch accumulates climb seconds every tick but only applies the
    /// drain once this many seconds have passed, to avoid a Saturation write every tick.</summary>
    public double ClimbSaturationFlushIntervalSeconds { get; set; } = 10.0;

    /// <summary>Delay, in milliseconds, before ClimbSpeedPatch retries applying climb scaling
    /// after the entity-link race (player.Entity null during construction).</summary>
    public int ClimbLinkRetryDelayMs { get; set; } = 2000;

    // â”€â”€ Branchy leaves passthrough (Elf) â”€â”€

    /// <summary>Trait code granting the branchy-leaves collision passthrough. Loaded from
    /// config so it is trivially changeable, mirroring DwarfTraitCode.</summary>
    public string ElfTraitCode { get; set; } = "rf-elf-positive";

    /// <summary>Master toggle for the branchy-leaves collision passthrough.</summary>
    public bool EnableBranchyLeavesPassthrough { get; set; } = true;

    /// <summary>Logs branchy-leaf boxes stripped vs. retained per FilterBranchyLeaves call.
    /// Default off -- diagnostic only, for validating the E3.4 foot-level exclusion rule during
    /// the manual test pass, not meant to run in production (this is a per-substep hot path).</summary>
    public bool LogLeafStandingBoxCounts { get; set; } = false;

    // â”€â”€ Tree proximity speed (Elf) â”€â”€

    /// <summary>Master toggle for the near-trees walkspeed bonus.</summary>
    public bool EnableTreeProximitySpeed { get; set; } = true;

    /// <summary>Scan radius in blocks around the entity for "log-grown" tree blocks.</summary>
    public int TreeProximityRadius { get; set; } = 5;

    /// <summary>Max walkspeed swing at full proximity strength (strength 1.0), applied via
    /// Stats.Set source "treeproximity". Separate from rf-elf-positive's own flat 0.08
    /// walkspeed trait bonus -- stacks additively, does not replace it.</summary>
    public double TreeProximityMaxBonus { get; set; } = 0.12;

    /// <summary>Minimum change in the computed walkspeed value before it is re-written via
    /// Stats.Set -- avoids per-tick sync writes.</summary>
    public double TreeProximityStatWriteThreshold { get; set; } = 0.02;

    /// <summary>Tick cadence, in seconds, for RFTreeProximityBehavior's tree scan.</summary>
    public double TreeProximityTickInterval { get; set; } = 3.0;

    // â”€â”€ Elf reduced hunger drain â”€â”€

    /// <summary>Master toggle for the Elf reduced-hunger-drain effect, parity with every other
    /// mechanic in this config. Unconditional for elves now (no attunement threshold) -- applied
    /// by PlayerRaceBehavior directly off IsElf.</summary>
    public bool EnableElfHungerDrainReduction { get; set; } = true;

    /// <summary>Hungerrate multiplier while active, applied as a Stats.Set delta (target - 1)
    /// under source "rf-elf-attunement" on the vanilla "hungerrate" category, mirroring
    /// HungerRateMult's convention. 0.85 = 15% less hunger drain.</summary>
    public double ElfHungerRateMult { get; set; } = 0.85;

    // â”€â”€ Tree climbing (Elf) â”€â”€

    /// <summary>Master toggle for letting Elves climb living tree trunks as if they were ladders,
    /// at plain vanilla ladder speed (no separate cost or
    /// speed curve, unlike ClimbSpeedFactor/ClimbSaturationPerSecond for dwarves).</summary>
    public bool EnableTreeClimbing { get; set; } = true;

    /// <summary>Master toggle for wrapping an Elf around the outside edge of a trunk instead of
    /// dropping when the gripped column goes diagonal. False restores the plain four-orthogonal-
    /// neighbour scan exactly, including its fixed north-first face pick. Goblin trunk climbing is
    /// governed by EnableGoblinCornerTraversal instead, not by this key.</summary>
    public bool EnableElfCornerTraversal { get; set; } = true;

    /// <summary>Physics ticks gravity stays suspended after the held trunk face disappears, while
    /// the diagonal scan looks for the surface around the edge. Physics is 1/30s, so 6 is ~0.2s.
    /// Zero disables the window, which also disables the diagonal scan.</summary>
    public int ElfCornerGraceTicks { get; set; } = 6;

    // â”€â”€ Fall damage reduction (Elf) â”€â”€

    /// <summary>Master toggle for the Elf fall damage reduction.</summary>
    public bool EnableFallDamageReduction { get; set; } = true;

    /// <summary>Fraction of fall damage removed for Elves, e.g. 0.6 = 60% less fall damage.</summary>
    public double FallDamageReductionFactor { get; set; } = 0.6;

    // â”€â”€ Telescopic vision / zoom (Elf) â”€â”€

    /// <summary>Master toggle for Elf telescopic vision.</summary>
    public bool EnableElfZoom { get; set; } = true;

    /// <summary>FOV multiplier at full zoom. Milder than Spyglass's 0.08 floor -- there's no
    /// tube prop framing the view here, so a spyglass-strength drop reads as a bug, not a body trait.</summary>
    public double ElfZoomFovMult { get; set; } = 0.5;

    /// <summary>Milliseconds for the FOV multiplier to ease fully between 1.0 and ElfZoomFovMult, either direction.</summary>
    public double ElfZoomTransitionMs { get; set; } = 400.0;

    /// <summary>Milliseconds RightMouseDown must be held continuously before the zoom target
    /// engages. Guards against the tick/render scheduling race between EntityControls.RightMouseDown
    /// (fixed 20ms tick) and Controls.HandUse (set from render-stage interaction dispatch) --
    /// without this, a container/block click can read as a one-tick zoom-then-cancel flicker.</summary>
    public double ElfZoomEngageDelayMs { get; set; } = 250.0;

    public bool EnableElfZoomAimFix { get; set; } = true;

    public double ElfZoomInTransitionMs { get; set; } = 700.0;

    public bool EnableElfLogRotate { get; set; } = true;

    public bool EnableElfBowAim { get; set; } = true;

    public double ElfBowAimSway { get; set; } = 0.1;

    public double ElfBowTireDelayMult { get; set; } = 3.0;

    public double ElfBowTiredSway { get; set; } = 1.0;

    // â”€â”€ Elf identity â”€â”€

    /// <summary>Tick cadence, in seconds, for PlayerRaceBehavior's race-cache refresh (after the
    /// immediate Initialize()-time refresh). Matches GoblinRotAuraTickInterval's 2.0s precedent.</summary>
    public double ElfIdentityTickInterval { get; set; } = 2.0;

    // â”€â”€ Step height (baseline + per-race override) â”€â”€

    /// <summary>Master toggle for the whole step-height system. False restores each player entity's
    /// own pre-existing StepHeight, elves included.</summary>
    public bool EnableStepHeight { get; set; } = true;

    /// <summary>Baseline StepHeight for every race without an override, humans (PlayerRace.None)
    /// included. Vanilla default is 0.6f; 1.0 is exactly the threshold FindSteppableCollisionBox
    /// checks against, so a player auto-climbs a full single-block obstacle. Vanilla's own
    /// clearance test still blocks low ceilings and undersized openings at any value.</summary>
    public double StepHeightValue { get; set; } = 1.0;

    /// <summary>ACTIVE: StepHeight for elves only, replacing StepHeightValue for them. Set it equal
    /// to StepHeightValue to put elves back on the baseline -- there is no separate elf toggle,
    /// because the ability is automatic and stance-independent.</summary>
    public double ElfStepHeightOverride { get; set; } = 2.0;

    /// <summary>StepHeight for Half-Giants only (proposal B13, approved 2026-10-01: walks up
    /// 2-block ledges). Replaces the model's own StepHeight, which the per-tick baseline reset
    /// would otherwise overwrite.</summary>
    public double HalfGiantStepHeightOverride { get; set; } = 2.1;

    /// <summary>DORMANT: the pre-M1 elf step height, read only by MigrateStepHeight. Never an
    /// active key again -- ElfStepHeightOverride carries the elf value now, and keeping the two
    /// separate is what stops the 2.0 elf default from migrating onto every race.</summary>
    public double ElfStepHeightValue { get; set; } = LegacyElfStepHeightDefault;

    /// <summary>0 = pre-M1 (elf-gated), 1 = M1 universal, 2 = baseline plus elf override.</summary>
    public int StepHeightRevision { get; set; }

    private const int CurrentStepHeightRevision = 2;

    /// <summary>The value ElfStepHeightValue shipped with while it was active; anything else in a
    /// pre-M1 file is a deliberate server tuning rather than an untouched default.</summary>
    private const double LegacyElfStepHeightDefault = 1.0;

    /// <summary>Carries a pre-M1 tuned elf value onto ElfStepHeightOverride rather than revision 1's
    /// StepHeightValue: that number was always chosen for elves, so it belongs on the elf key now
    /// that one exists again. A config already at revision 1 keeps whatever StepHeightValue it was
    /// given -- an explicit universal choice is not re-interpreted as an elf-only one. Never carries
    /// EnableElfStepHeight: disabling an elf-only perk is not the same decision as opting out of
    /// stepping entirely, so that stays a fresh choice. Configs with no ElfStepHeightOverride key
    /// simply take its 2.0 default, which is how every existing install gets the elf default.</summary>
    internal bool MigrateStepHeight()
    {
        if (StepHeightRevision >= CurrentStepHeightRevision) return false;

        if (StepHeightRevision < 1 && ElfStepHeightValue != LegacyElfStepHeightDefault)
            ElfStepHeightOverride = ElfStepHeightValue;

        StepHeightRevision = CurrentStepHeightRevision;
        return true;
    }

    internal bool MigrateBandSizes()
    {
        if (BandSizesRevision >= 1)
        {
            return false;
        }
        if (BandSizes != null && BandSizes.Lean == 0.9)
        {
            BandSizes.Lean = 1.0;
        }
        BandSizesRevision = 1;
        return true;
    }

    internal bool MigrateOrcTuning()
    {
        if (OrcTuningRevision >= 1)
        {
            return false;
        }
        if (FrenzySatietyGate == 0.5)
        {
            FrenzySatietyGate = 0.25;
        }
        if (BurnProteinPerHp == 0.005)
        {
            BurnProteinPerHp = 0.03;
        }
        OrcTuningRevision = 1;
        return true;
    }

    /// <summary>Trait code for the orc race. Note the model itself is spelled "ork" in racialequality/PlayerModelLib -- "orc" is this mod's own naming.</summary>
    public string OrcTraitCode { get; set; } = "rf-orc-positive";

    public bool EnableHaze { get; set; } = true;

    public double HazeRenderRange { get; set; } = 24.0;

    public int HazeTickIntervalMs { get; set; } = 150;

    public int HazeOpacity { get; set; } = 70;

    public double HazeParticleSize { get; set; } = 0.12;

    public double HazeLifeSeconds { get; set; } = 18.0;

    public double HazeBurnDensity { get; set; } = 3.0;

    public double HazeFrenzyDensity { get; set; } = 6.0;

    public bool HazeWindAffected { get; set; } = true;

    public int HazeBurnGlow { get; set; } = 80;

    public int HazeFrenzyGlow { get; set; } = 30;

    public int[] HazeBurnColorRgb { get; set; } = new int[3] { 230, 60, 30 };

    public int[] HazeFrenzyColorRgb { get; set; } = new int[3] { 150, 130, 110 };

    // â”€â”€ Bands (Orc, Phase 3) â”€â”€

    /// <summary>Master toggle for the Band mechanic (state machine, entitySize, and stat
    /// application). Independent of EnableThew -- Thew must still be on for bands to have
    /// anything to key off, but this lets bands be disabled while keeping Thew itself running.</summary>
    public bool EnableBands { get; set; } = true;

    /// <summary>Tick cadence, in seconds, for BandBehavior's slow evaluation (band
    /// hysteresis checks). Matches ThewTickInterval's cadence by convention, independently
    /// tunable.</summary>
    public double BandTickInterval { get; set; } = 6.0;

    /// <summary>Thew value at which Lean crosses up into Standard, and Standard up into Bulky.
    /// Hysteresis gap vs BandDownThresholds is deliberate -- see BandDownThresholds.</summary>
    public OrcBandUpDown BandUpThresholds { get; set; } = new OrcBandUpDown { LeanToStandard = 0.35, StandardToBulky = 0.70 };

    /// <summary>Thew value below which Standard falls back to Lean, and Bulky falls back to
    /// Standard. Set below the corresponding up-threshold (0.30 &lt; 0.35, 0.64 &lt; 0.70) so a
    /// player sitting near the boundary doesn't flicker bands every tick.</summary>
    public OrcBandUpDown BandDownThresholds { get; set; } = new OrcBandUpDown { LeanToStandard = 0.30, StandardToBulky = 0.64 };

    /// <summary>Target entitySize (WatchedAttributes, real hitbox via PlayerModelLib) per band.
    /// Orc practical max is entitySize 1.5 (T3, notes/orc-phase0-results.md) -- these sit well
    /// inside it. MinCollisionBox/MaxCollisionBox on ork-char.json (0.86-1.35) never clamp these.</summary>
    public OrcBandTriple BandSizes { get; set; } = new OrcBandTriple
    {
        Lean = 1.0,
        Standard = 1.15,
        Bulky = 1.3
    };

    public int BandSizesRevision { get; set; }

    public bool EnableHeadroomGuard { get; set; } = true;

    public double HeadroomGuardMinStandingHeight { get; set; } = 2.0;

    public double HeadroomGuardEyeMargin { get; set; } = 0.25;

    public int OrcTuningRevision { get; set; }

    /// <summary>Max entitySize change per real second, either direction. entitySize now tracks
    /// Thew continuously (see BandBehavior.ComputeTargetSize), not band membership, so this rate
    /// cap is what makes growth/shrink read as a slow drift rather than an instant snap -- e.g.
    /// the full Lean-to-Standard anchor gap (0.90 to 1.12, 0.22) takes 0.22/0.0007 =~ 314s (5.2
    /// real minutes) to fully close.</summary>
    public double SizeChangeRatePerSecond { get; set; } = 0.0007;

    /// <summary>Grid step entitySize is quantized to before writing to WatchedAttributes -- each
    /// write triggers a client mesh rebuild via PlayerModelLib (MarkShapeModified) plus an eye-height
    /// recompute, so writing on every tick (as the raw rate cap would) causes visible model
    /// twitching. The rebuild is the visible cost, not the size delta, so bias this upward: tune up
    /// until a size step becomes visible, then back off one step. Default 0.01 -> ~22 writes across
    /// a full Lean-Standard glide (0.22 / 0.01).</summary>
    public double EntitySizeWriteThreshold { get; set; } = 0.01;

    /// <summary>Per-band hungerrate multiplier, applied as a Stats.Set delta (target - 1) under
    /// source "rf-orc-band" on the vanilla "hungerrate" category. Lean unmodified (1.0),
    /// Standard 1.3x, Bulky 1.8x.</summary>
    public OrcBandTriple HungerRateMult { get; set; } = new OrcBandTriple
    {
        Lean = 1.0,
        Standard = 1.0,
        Bulky = 1.0
    };

    /// <summary>Per-band walkspeed delta (already in Stats.Set-delta units, not a target
    /// multiplier), applied under source "rf-orc-band" on "walkspeed". Lean unmodified.</summary>
    public OrcBandTriple WalkSpeedDelta { get; set; } = new OrcBandTriple { Lean = 0.0, Standard = -0.05, Bulky = -0.15 };

    /// <summary>Per-band extra max-HP points, applied via Stats.Set on "maxhealthExtraPoints"
    /// (delta units == literal HP points added, per EntityBehaviorHealth.UpdateMaxHealth's
    /// "GetBlended(...) - 1f" formula) followed by an explicit UpdateMaxHealth() call, since
    /// nothing else re-triggers it off a bare Stats.Set.</summary>
    public OrcBandTriple MaxHpExtraPoints { get; set; } = new OrcBandTriple
    {
        Lean = 0.0,
        Standard = 2.0,
        Bulky = 6.0
    };

    /// <summary>Per-band delta on the vanilla "animalSeekingRange" blended stat (consumed live in
    /// AiTaskBaseTargetable.CanSensePlayer, no Harmony patch needed). Lean is the stalker/
    /// provisioner band (animals notice it least), Bulky the loudest.</summary>
    public OrcBandTriple AnimalSeekingRangeDelta { get; set; } = new OrcBandTriple { Lean = -0.15, Standard = 0.15, Bulky = 0.40 };

    /// <summary>Bulky-only melee damage delta, applied under source "rf-orc-band" on the vanilla
    /// "meleeWeaponsDamage" category (registered EntityPlayer.cs:393, consumed EntityAgent.cs:390).
    /// Lean/Standard get 0 (no entry needed, but written as 0 to keep the source key's presence
    /// uniform across bands and simplify removal on race-swap-away).</summary>
    public double BulkyMeleeDamageBonus { get; set; } = 0.12;

    /// <summary>Per-band extra delta on "rangedWeaponsAcc", stacked on top of the race-wide -0.25
    /// baseline (raceframework's rf-orc-negative trait). Only Bulky gets an extra penalty.
    /// Combined worst case (-0.40 off a base of 1.0) stays well clear of where BaseAimingAccuracy's formula degrades as the blended value approaches 0.</summary>
    public OrcBandTriple RangedAccDelta { get; set; } = new OrcBandTriple
    {
        Lean = 0.0,
        Standard = 0.0,
        Bulky = 0.0
    };

    /// <summary>Bulky-only delta on "armorWalkSpeedAffectedness" (real vanilla-registered stat,
    /// EntityPlayer.cs:404; already used by dwarf -0.85 / elf-negative +0.8 in traits.json).
    /// -0.5 == "halved" per the locked table, by the same delta convention as those two existing
    /// uses (delta -1.0 would fully cancel armor's walk-speed penalty at GetBlended()==0).</summary>
    public double BulkyArmorWalkSpeedAffectednessDelta { get; set; } = -0.5;

    /// <summary>Per-band delta on "jumpHeightMul". Zero deltas preserve vanilla jumping while
    /// retaining the reversible config surface (blended == 1 + sum of source deltas).</summary>
    public OrcBandTriple JumpHeightMulDelta { get; set; } = new OrcBandTriple { Lean = 0.0, Standard = 0.0, Bulky = 0.0 };

    public bool EnableOrcBiggest { get; set; } = true;

    public double OrcBiggestSize { get; set; } = 1.45;

    public double OrcBiggestMaxHpExtraPoints { get; set; } = 2.0;

    public double OrcBiggestSprintSpeedDelta { get; set; } = -0.05;

    public double OrcBiggestPreyMinVolume { get; set; } = 1.7;

    public string[] OrcBiggestPreyCodes { get; set; } = new string[0];

    public double OrcBiggestKeepOnlineHours { get; set; } = 12.0;

    public double OrcBiggestAbsenceDays { get; set; } = 7.0;

    public bool EnableOrcRendBands { get; set; } = true;

    public double OrcBulkyFadeOnlineHours { get; set; } = 6.0;

    public double OrcBandDropWarnMinutes { get; set; } = 30.0;

    public double OrcBandGrowlProteinMargin { get; set; } = 0.03;

    public double OrcStomachGrowlCooldownSeconds { get; set; } = 300.0;

    public string OrcStomachGrowlSound { get; set; } = "rfmechanics:sounds/orc/stomach-growl-1";

    public double OrcStomachGrowlPitch { get; set; } = 0.8;

    public double OrcStomachGrowlVolume { get; set; } = 1.0;

    public double OrcStomachGrowlRange { get; set; } = 24.0;

    // â”€â”€ Burn-to-survive (Orc, Phase 4) â”€â”€

    /// <summary>Master toggle for the Burn-to-Survive mechanic. Independent of EnableThew's own
    /// toggle, same convention as EnableBands -- Thew must still be on for there to be anything
    /// to burn, but this lets burn be disabled while Thew/Bands keep running.</summary>
    public bool EnableBurn { get; set; } = true;

    /// <summary>Tick cadence, in seconds, for BurnBehavior's slow evaluation (entry/exit
    /// check). Matches ThewBehavior/BandBehavior's cadence by convention, independently
    /// tunable.</summary>
    public double BurnSlowTickInterval { get; set; } = 6.0;

    /// <summary>Locked design value: peak heal rate (hp/s) the cubic curve approaches as
    /// healthFrac -&gt; 0 -- heal/s = BurnMaxHealPerSecond * (1-healthFrac)^BurnCurveExponent.</summary>
    public double BurnMaxHealPerSecond { get; set; } = 1.5;

    /// <summary>Locked design value: exponent on the cubic burn curve. Also the default for FrenzyCurveExponent (same shape family), though independently configurable.</summary>
    public double BurnCurveExponent { get; set; } = 3.0;

    public double BurnProteinPerHp { get; set; } = 0.03;

    public double BurnProteinFloor { get; set; } = 0.02;

    public double BurnHealthFracStart { get; set; } = 0.5;

    /// <summary>Interval, in milliseconds, of the fast game-tick listener registered only while
    /// burn conditions hold (entered/exited on the shared 6s slow tick and immediately on
    /// damage received). Too coarse a listener would make burn feel laggy in combat; this is
    /// deliberately much faster than the 6s Thew/Band cadence, but only runs while burning.</summary>
    public int BurnFastTickMs { get; set; } = 500;

    public bool EnableOrcLowHealthHeal { get; set; } = true;

    public double OrcHealStopFrac { get; set; } = 0.75;

    public double OrcHealSatietyPerHp { get; set; } = 0.03;

    public double OrcHighHealthRegenMul { get; set; } = 0.5;

    public double OrcBloodedRegenHpPerSecond { get; set; } = 0.1;

    public double OrcHealPvpWindowSeconds { get; set; } = 15.0;

    public double OrcHealPvpRateMul { get; set; } = 0.5;

    // â”€â”€ Frenzy (Orc) â”€â”€

    /// <summary>Master toggle for Frenzy.</summary>
    public bool EnableFrenzy { get; set; } = true;

    /// <summary>satFrac at/above which Frenzy's ramp is zero -- passive, no activation event, just
    /// recomputed from current satFrac every fast tick.</summary>
    public double FrenzySatietyGate { get; set; } = 0.25;

    /// <summary>Walkspeed delta (Stats.Set-delta units, matching WalkSpeedDelta's convention) at
    /// the curve's peak (satFrac -&gt; 0), scaled by curveMult at every point below the gate.</summary>
    public double FrenzyMaxSpeedBonus { get; set; } = 0.25;

    /// <summary>Peak jumpHeightMul delta, scaled by the Frenzy curve. Zero preserves vanilla
    /// jumping while retaining the reversible config surface.</summary>
    public double FrenzyMaxJumpBonus { get; set; } = 0.0;

    /// <summary>satFrac below which Frenzy's bonus starts incurring FrenzyDebt. Above this
    /// threshold (but still under FrenzySatietyGate) the bonus is free.</summary>
    public double FrenzyDebtSatietyThreshold { get; set; } = 0.25;

    public double FrenzyProteinPerGameHour { get; set; } = 0.05;

    /// <summary>Interval, in milliseconds, of Frenzy's fast game-tick listener, registered
    /// unconditionally in Initialize (Frenzy is passive, no start/stop). Mirrors BurnFastTickMs
    /// by default, independently tunable.</summary>
    public int FrenzyFastTickMs { get; set; } = 500;

    public bool EnableOrcRoar { get; set; } = true;

    public int OrcRoarTapMs { get; set; } = 400;

    public double OrcRoarSoundCooldownSeconds { get; set; } = 30.0;

    public double OrcRoarNearRange { get; set; } = 32.0;

    public double OrcRoarFarRange { get; set; } = 300.0;

    public double OrcRoarFarPlayDistance { get; set; } = 12.0;

    public double OrcRoarFarMinVolume { get; set; } = 0.25;

    public double[] OrcRoarPitchByStep { get; set; } = new double[4] { 1.0, 0.9, 0.8, 0.7 };

    public double OrcRoarFrenzyCooldownMinutes { get; set; } = 10.0;

    public double OrcRoarFrenzyRange { get; set; } = 24.0;

    public double OrcBiggestRoarFrenzyRange { get; set; } = 48.0;

    public double OrcRoarSatietyCost { get; set; } = 150.0;

    public double OrcRoarFleeRange { get; set; } = 16.0;

    public double OrcRoarFleeMaxVolume { get; set; } = 0.4;

    public double OrcRoarFleeSeconds { get; set; } = 6.0;

    public bool EnableOrcBloodFrenzy { get; set; } = true;

    public double OrcFrenzyBloodRange { get; set; } = 16.0;

    public double OrcOwnBleedSeconds { get; set; } = 13.0;

    public double OrcFrenzyLingerSeconds { get; set; } = 20.0;

    public double OrcFrenzySatietyPerSecond { get; set; } = 3.0;

    public int OrcBloodScanIntervalMs { get; set; } = 2000;

    public double OrcFrenzyBreathRange { get; set; } = 12.0;

    public string OrcFrenzyBreathSound { get; set; } = "game:sounds/creature/bear/growl1";

    public double OrcFrenzyBreathVolume { get; set; } = 0.25;

    public double OrcFrenzyBreathPitch { get; set; } = 0.75;

    // The five OrcWildResist settings above are retained only for config compatibility.
    // Their old health-dependent/animal-only patch is retired; none affects this prototype.
    public bool EnableOrcNaturalProtection { get; set; } = true;

    public bool EnableOrcSkinChestRule { get; set; } = true;

    public double OrcSkinLeanFlat { get; set; } = 0.3;

    public double OrcSkinLeanRelative { get; set; } = 0.4;

    public double OrcSkinStandardFlat { get; set; } = 0.5;

    public double OrcSkinStandardRelative { get; set; } = 0.75;

    public int OrcSkinStandardTier { get; set; } = 1;

    public double OrcSkinBulkyFlat { get; set; } = 0.6;

    public double OrcSkinBulkyRelative { get; set; } = 0.77;

    public int OrcSkinBulkyTier { get; set; } = 2;

    public bool EnableOrcBandVoice { get; set; } = true;

    public double[] OrcVoicePitchOffsetByStep { get; set; } = new double[4] { 0.0, -0.05, -0.1, -0.15 };

    public double[] OrcStepPitchByStep { get; set; } = new double[4] { 1.0, 0.95, 0.9, 0.85 };

    public double[] OrcStepVolumeByStep { get; set; } = new double[4] { 1.0, 1.05, 1.1, 1.15 };

    public bool EnableOrcFists { get; set; } = true;

    public double OrcFistDamageLean { get; set; } = 2.0;

    public double OrcFistDamageStandard { get; set; } = 3.0;

    public double OrcFistDamageBulky { get; set; } = 4.0;

    public double OrcBulkyKnockback { get; set; } = 1.5;

    public string OrcFistHitSound { get; set; } = "game:sounds/thud";

    public double OrcFistHitPitchBulky { get; set; } = 0.75;

    // â”€â”€ Darkvision (Goblin) â”€â”€

    /// <summary>Master toggle for the Goblin darkvision effect. Client-side only feature (no
    /// server authority), but still gets a toggle for parity with every other mechanic in this
    /// config.</summary>
    public bool EnableGoblinDarkvision { get; set; } = false;

    /// <summary>Trait code for the goblin race. Loaded from config so it is trivially changeable,
    /// mirroring DwarfTraitCode/ElfTraitCode/OrcTraitCode.</summary>
    public string GoblinTraitCode { get; set; } = "rf-goblin-positive";

    /// <summary>Trait code for the Half-Giant. Race Framework attaches it to Racial Equality's
    /// `halfgiant` model as a PlayerModelLib ExtraTrait; vanilla HasTrait reads those from the
    /// "extraTraits" watched attribute (CharacterSystem.cs:534), so no model-code lookup is needed.</summary>
    public string HalfGiantTraitCode { get; set; } = "rf-halfgiant-positive";

    public string FrogTraitCode { get; set; } = "rf-amphitari-positive";

    public bool EnableFrogPressureResist { get; set; } = true;

    public int FrogPressureLayerOneMin { get; set; } = 10;

    public int FrogPressureLayerOneMax { get; set; } = 30;

    public double FrogPressureLayerOneMul { get; set; } = 0.25;

    public bool EnableFrogChargedJumps { get; set; } = true;

    public double FrogJumpMinThirst { get; set; } = 150.0;

    public double FrogRunChargeSeconds { get; set; } = 0.7;

    public double FrogRunChargeStartFraction { get; set; } = 0.3;

    public double FrogRunJumpBaseUp { get; set; } = 0.08;

    public double FrogRunJumpUp { get; set; } = 0.2;

    public double FrogRunJumpForward { get; set; } = 0.18;

    public int FrogRunJumpForwardDelayMs { get; set; } = 135;

    public int FrogRunJumpForwardEaseMs { get; set; } = 150;

    public int FrogRunJumpForwardMaxMs { get; set; } = 1000;

    public double FrogCrouchChargeSeconds { get; set; } = 1.4;

    public double FrogCrouchJumpBaseUp { get; set; } = 0.08;

    public double FrogCrouchJumpUp { get; set; } = 0.385;

    public double FrogCrouchJumpForward { get; set; } = 0.385;

    public bool EnableFrogBogStance { get; set; } = true;

    public double FrogBogWalkSpeedDelta { get; set; } = -0.35;

    public double FrogBogSeekingRangeDelta { get; set; } = -0.5;

    public int FrogBogToggleDebounceMs { get; set; } = 200;

    public bool EnableFrogCamouflage { get; set; } = true;

    public double FrogCamouflageMinAlpha { get; set; } = 0.55;

    public double FrogCamouflageFadeSeconds { get; set; } = 10.0;

    public double FrogCamouflageRecoverSeconds { get; set; } = 1.0;

    public double FrogCamouflageTintStrength { get; set; } = 0.6;

    public double FrogCamouflageNametagAlpha { get; set; } = 0.8;

    public bool EnableFrogWading { get; set; } = true;

    public double FrogWadingSpeedFactor { get; set; } = 2.25;

    public double FrogSwimLineAboveFeet { get; set; } = 1.08;

    public bool EnableFrogWadingNoSilt { get; set; } = true;

    public bool EnableFrogWadingCalmsFish { get; set; } = true;

    public bool EnableFrogWaterRefill { get; set; } = true;

    public double FrogWaterRefillSwimRate { get; set; } = 12.5;

    public double FrogWaterRefillWadeRate { get; set; } = 10.0;

    public bool EnableFrogFreshWaterNoHunger { get; set; } = true;

    public double FrogDrinkHydrationMul { get; set; } = 0.5;

    public bool EnableEntitySizeClamp { get; set; } = true;

    public bool EnableModelCodeGuard { get; set; } = true;

    public bool EnableHalfGiantSprintHunger { get; set; } = true;

    public double HalfGiantSprintHungerMultiplier { get; set; } = 2.0;

    /// <summary>Master toggle for the Half-Giant's water body (wading, breath, swim-up, wading
    /// speed). False restores vanilla water handling for Half-Giants.</summary>
    public bool EnableHalfGiantWater { get; set; } = true;

    /// <summary>The Half-Giant swims only once water reaches this far below its eye. 0.48 is a
    /// human's gap (eye 1.7, vanilla swim line 1.85 x 0.66), so it wades in 3-deep water.</summary>
    public double HalfGiantSwimLineBelowEye { get; set; } = 0.48;

    /// <summary>Scales the Half-Giant's upward swim stroke. 0.5 with HalfGiantSwimSink 0.3 matches a
    /// dwarf's swimSpeed -0.5 / buoyancy -0.3 rise; 0.45 is Miles's "slightly worse" (2026-10-01).
    /// At 0.4 look-up+forward only holds the eye 0.02 above water (model in the SQ-33 handoff).</summary>
    public double HalfGiantSwimUpFactor { get; set; } = 0.45;

    /// <summary>Extra downward pull while the Half-Giant swims, as a fraction of in-water gravity
    /// (the dwarf trait's buoyancy -0.3). Not applied while wading.</summary>
    public double HalfGiantSwimSink { get; set; } = 0.3;

    /// <summary>Multiplies the Half-Giant's walk speed while wading (vanilla divides any walk in
    /// liquid by 2.5). 1.2 on top of the trait's walkspeed +0.25 makes it wade about 1.5x as fast
    /// as a human (Miles, 2026-10-01).</summary>
    public double HalfGiantWadingSpeedFactor { get; set; } = 1.6;

    /// <summary>Client: on a Half-Giant's first-ever third-person view, zoom out HalfGiantCameraZoomOutSteps;
    /// afterwards remember the player's own distance across sessions, which the game does not save
    /// (Miles, 2026-10-01: "just once ever as long as it remembers that setting").</summary>
    public bool EnableHalfGiantCamera { get; set; } = true;

    public int HalfGiantCameraZoomOutSteps { get; set; } = 2;

    public bool EnableHalfGiantReach { get; set; } = true;
    public double HalfGiantPickingRange { get; set; } = 9.45;

    public double HalfGiantPickupVerticalRadius { get; set; } = 2.5;
    public bool EnableHalfGiantQuarry { get; set; } = true;
    public double HalfGiantQuarryMiningSpeed { get; set; } = 2.8;
    public float HalfGiantQuarrySatietyCost { get; set; } = 10f;

    public bool EnableHalfGiantAnimalCarry { get; set; } = true;
    public double HalfGiantAnimalCarryReach { get; set; } = 7.0;
    // Half-angle of the pickup-only aim assist around the look ray. 8 deg covers a chicken's half-width (0.25)
    // at a 3-block chase distance (atan(0.25/3) ~ 4.8 deg) with margin for faster fauna, while staying tight
    // enough not to also catch an unrelated animal standing nearby.
    public double HalfGiantAnimalCarryConeDegrees { get; set; } = 8.0;
    // Miles's 2026-10-07 tuning: 1000 ms deliberate put-down time, up from the 500 ms spam guard.
    public int HalfGiantAnimalCarryReleaseGuardMilliseconds { get; set; } = 1000;
    public string HalfGiantAnimalCarryReferenceEntityCode { get; set; } = "game:bear-brown-adult-male";
    public double HalfGiantAnimalCarryMaximumVolume { get; set; }
    public double HalfGiantAnimalCarryMaximumDimension { get; set; }
    public string[] HalfGiantAnimalCarryAllowCodes { get; set; } = Array.Empty<string>();
    public string[] HalfGiantAnimalCarryDenyCodes { get; set; } = Array.Empty<string>();
    // Smaller bear variants fall under the bear-volume limit, but no bear is carryable.
    public string[] HalfGiantAnimalCarryDenyCodePathPrefixes { get; set; } = new[] { "bear-" };
    // Drifters lack the vanilla animal tag; bowtorn and shiver stay excluded because their codes differ.
    public string[] HalfGiantAnimalCarryTagExemptCodePathPrefixes { get; set; } = new[] { "drifter-" };
    // Provisional until Miles's test: shorter than animal reach so a pickup cannot pull a hostile out of a fight at range.
    public double HalfGiantAnimalCarryTagExemptReach { get; set; } = 3.0;
    public Dictionary<string, HalfGiantAnimalCarrySizeOverride> HalfGiantAnimalCarrySizeOverrides { get; set; } = new();
    public Dictionary<string, string> HalfGiantAnimalCarryDisplayItems { get; set; } = new();
    public int HalfGiantAnimalCarryRevision { get; set; }

    public bool EnableHalfGiantAnimalThrow { get; set; } = true;
    // Motion units are blocks per 1/60 s, as for projectiles; 0.45 carries a chicken roughly as far as a thrown stone.
    public double HalfGiantAnimalThrowSpeed { get; set; } = 0.45;
    public double HalfGiantAnimalThrowMinimumSpeed { get; set; } = 0.15;
    // A chicken's hitbox (0.5 × 0.5 × 0.6); larger creatures slow with the square root of their volume.
    public double HalfGiantAnimalThrowFullSpeedVolume { get; set; } = 0.15;
    public double HalfGiantAnimalThrowDamagePerVolume { get; set; } = 3.0;
    public double HalfGiantAnimalThrowMinimumDamage { get; set; } = 1.0;
    public double HalfGiantAnimalThrowMaximumDamage { get; set; } = 6.0;
    public double HalfGiantAnimalThrowFlightTimeoutSeconds { get; set; } = 5.0;
    // Provisional until Miles's test: keeps a thrown drifter from being used to dump hostiles into someone else's claim.
    public bool HalfGiantAnimalThrowRemovesHostilesInForeignClaims { get; set; } = true;

    public bool EnableHalfGiantRockPull { get; set; } = true;
    // Counted among the four sides and the top: 2 admits edges and corners, but not flat ground or wall faces.
    public int HalfGiantRockPullMinOpenFaces { get; set; } = 2;

    public double HalfGiantRockPullSeconds { get; set; } = 3.0;
    public double HalfGiantRockThrowDamage { get; set; } = 6.0;
    // Knockback strength is Weight × speed × 10, so 0.5 at launch speed is about twice a melee hit's 1.0.
    public double HalfGiantRockThrowWeight { get; set; } = 0.5;
    // Blocks per 1/60 s; a vanilla thrown stone leaves the hand at 0.5, and a whole rock is heavier.
    public double HalfGiantRockThrowSpeed { get; set; } = 0.4;
    public double HalfGiantRockThrowFlightTimeoutSeconds { get; set; } = 10.0;

    // Shared by rocks, carried animals and drifters. The quick throw still fires at ThrowWindupSeconds (0.35s);
    // holding to this point instead swaps to the full pull-back pose and the stronger throw below.
    // Miles's 2026-10-07 tuning: 2.0 s full charge, up from 1.0 s.
    public double HalfGiantThrowFullChargeSeconds { get; set; } = 2.0;
    // Miles's 2026-10-07 tuning: a full charge now throws 2x as fast/far as the unchanged quick throw, up from 1.5x.
    public double HalfGiantThrowFullChargeSpeedMultiplier { get; set; } = 2.0;

    /// <summary>Revision 1 moves only the shipped local-trial boar reference and 3.5-block reach to the bear
    /// limit and 7-block reach. Revision 2 changes no values: older files lack the tag-exempt keys, so they
    /// load with the drifter defaults. Custom values stay.</summary>
    internal bool MigrateHalfGiantAnimalCarry()
    {
        if (HalfGiantAnimalCarryRevision >= 2) return false;
        if (HalfGiantAnimalCarryRevision < 1)
        {
            if (HalfGiantAnimalCarryReach == 3.5) HalfGiantAnimalCarryReach = 7.0;
            if (HalfGiantAnimalCarryReferenceEntityCode is "game:pig-eurasian-adult-elder-male" or "game:pig-eurasian-elder-male")
                HalfGiantAnimalCarryReferenceEntityCode = "game:bear-brown-adult-male";
        }
        HalfGiantAnimalCarryRevision = 2;
        return true;
    }

    public int HalfGiantThrowTuningRevision { get; set; }

    public int HalfGiantWadingRevision { get; set; }

    public int FrogWadingRevision { get; set; }

    public string GnomeTraitCode { get; set; } = "rf-gnome-positive";

    public string[] GnomeCharmItemCodes { get; set; } = new string[1] { "canjewelry:cansimplenecklace-*" };

    public int GnomeNoiseCharmCost { get; set; } = 1;

    public int GnomeFalseWallCharmCost { get; set; } = 5;

    public int GnomeFalseWallMax { get; set; } = 6;

    public bool EnableGnomeFalseWallUnloadedKeep { get; set; } = true;

    public double GnomeCharmFillSeconds { get; set; } = 10.0;

    public double GnomeBurrowCeiling { get; set; } = 1.0;

    public int GnomePropCharmCost { get; set; } = 1;

    public double GnomePropCostSeconds { get; set; } = 10.0;

    public float GnomePropWalkFactor { get; set; } = 0.4f;

    public string[] GnomePropDenyBlocks { get; set; } = Array.Empty<string>();

    public double GnomeBurstWallRange { get; set; } = 8.0;

    public float GnomeBurstBonus { get; set; } = 1f;

    public double GnomeBurstSeconds { get; set; } = 5.0;

    public double GnomeBurstCooldownSeconds { get; set; } = 60.0;

    public double GnomeBurstCallSeenRange { get; set; } = 12.0;

    public double GnomeBurstCallConeDegrees { get; set; } = 30.0;

    public double GnomeTrickCooldownSeconds { get; set; } = 2.0;

    public double GnomeNoiseAimRange { get; set; } = 30.0;

    public bool GnomeNoiseSparkle { get; set; } = true;

    public float GnomeNoiseHearRange { get; set; } = 24f;

    public int GnomeTrickGridHoldMs { get; set; } = 400;

    public bool GnomeChimeEnabled { get; set; } = true;

    [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
    public List<GnomeNoiseSound> GnomeNoiseSounds { get; set; } = new List<GnomeNoiseSound>
    {
        new GnomeNoiseSound
        {
            Name = "footsteps",
            Assets = new string[3] { "game:sounds/walk/stone1", "game:sounds/walk/stone2", "game:sounds/walk/stone3" }
        },
        new GnomeNoiseSound
        {
            Name = "door",
            Assets = new string[1] { "game:sounds/block/door" }
        },
        new GnomeNoiseSound
        {
            Name = "chest",
            Assets = new string[1] { "game:sounds/block/chestopen" }
        },
        new GnomeNoiseSound
        {
            Name = "creak",
            Assets = new string[4] { "game:sounds/block/creak/woodcreak_1", "game:sounds/block/creak/woodcreak_2", "game:sounds/block/creak/woodcreak_3", "game:sounds/block/creak/woodcreak_4" }
        },
        new GnomeNoiseSound
        {
            Name = "knock",
            Assets = new string[1] { "rfmechanics:sounds/oresong/knock" }
        },
        new GnomeNoiseSound
        {
            Name = "wolf",
            Assets = new string[7] { "game:sounds/creature/wolf/howl1", "game:sounds/creature/wolf/howl2", "game:sounds/creature/wolf/howl3", "game:sounds/creature/wolf/howl4", "game:sounds/creature/wolf/howl5", "game:sounds/creature/wolf/howl6", "game:sounds/creature/wolf/howl7" }
        },
        new GnomeNoiseSound
        {
            Name = "bear",
            Assets = new string[2] { "game:sounds/creature/bear/growl1", "game:sounds/creature/bear/growl2" }
        },
        new GnomeNoiseSound
        {
            Name = "drifter",
            Assets = new string[4] { "game:sounds/creature/drifter-idle1", "game:sounds/creature/drifter-idle2", "game:sounds/creature/drifter-idle3", "game:sounds/creature/drifter-idle4" }
        },
        new GnomeNoiseSound
        {
            Name = "gnome",
            Assets = new string[1] { "rfmechanics:sounds/gnome/gnome-call" }
        }
    };

    public string HalflingTraitCode { get; set; } = "rf-halfling-positive";

    public bool EnableHalflingState { get; set; } = true;

    public double HalflingStateTickSeconds { get; set; } = 6.0;

    public double HalflingHungryEnterFraction { get; set; } = 0.25;

    public double HalflingHungryClearFraction { get; set; } = 0.32;

    public double HalflingWellFedLevelFraction { get; set; } = 0.5;

    public double HalflingWellFedClearLevelFraction { get; set; } = 0.44;

    public int HalflingWellFedMinCategories { get; set; } = 4;

    public double HalflingHungryMaxHpExtraPoints { get; set; } = -3.0;

    public double HalflingWellFedMaxHpExtraPoints { get; set; } = 2.0;

    public double HalflingWellFedWarmthBonus { get; set; } = 1.0;

    public double HalflingHungryToxToleranceMul { get; set; } = 0.5;

    public double HalflingFedToxToleranceMul { get; set; } = 0.8;

    public double HalflingWellFedToxToleranceMul { get; set; } = 1.3;

    public double HalflingBarefootWellFedAnimalSeekingRangeDelta { get; set; } = -0.4;

    public double HalflingBarefootWalkSpeedDelta { get; set; } = 0.05;

    public bool EnableHalflingGrowl { get; set; } = true;

    public double HalflingGrowlMinSeconds { get; set; } = 40.0;

    public double HalflingGrowlMaxSeconds { get; set; } = 90.0;

    public double HalflingGrowlRange { get; set; } = 8.0;

    public double HalflingGrowlVolume { get; set; } = 0.6;

    public string HalflingGrowlSound { get; set; } = "game:sounds/weather/lowgrumble";

    public string HalflingGrowlOthersSound { get; set; } = "game:sounds/player/drink1";

    public double HalflingGrowlOthersPitch { get; set; } = 0.65;

    public double HalflingGrowlOthersVolume { get; set; } = 0.5;

    public int[] HalflingMealHours { get; set; } = new int[7] { 7, 9, 11, 13, 16, 19, 21 };

    public bool EnableHalflingLoudFeet { get; set; } = true;

    public double HalflingLoudFeetRange { get; set; } = 16.0;

    public string HalflingLoudFeetSound { get; set; } = "game:sounds/thud";

    public bool EnableHalflingHearthRule { get; set; } = true;

    public int HalflingHearthRadius { get; set; } = 4;

    public double HalflingAwayFromHearthNutritionMul { get; set; } = 0.5;

    public bool EnableHalflingPackedLunch { get; set; } = true;

    public string[] HalflingPackedLunchWraps { get; set; } = new string[2] { "game:cattailtops", "game:papyrustops" };

    public double HalflingPackedLunchPerishMul { get; set; } = 0.5;

    public int HalflingPackedLunchHoldMs { get; set; } = 600;

    public bool EnableHalflingPackedLunchClaimCheck { get; set; } = true;

    public bool EnableHalflingSilentFeet { get; set; } = true;

    /// <summary>Miles's 2026-10-07 tuning: 2.0 s full charge, 2.0x power, 1000 ms set-down guard. Replaces
    /// each value only while it still matches its old default, so deliberate custom values survive.</summary>
    internal bool MigrateHalfGiantThrowTuning()
    {
        if (HalfGiantThrowTuningRevision >= 1) return false;
        if (HalfGiantThrowFullChargeSeconds == 1.0) HalfGiantThrowFullChargeSeconds = 2.0;
        if (HalfGiantThrowFullChargeSpeedMultiplier == 1.5) HalfGiantThrowFullChargeSpeedMultiplier = 2.0;
        if (HalfGiantAnimalCarryReleaseGuardMilliseconds == 500) HalfGiantAnimalCarryReleaseGuardMilliseconds = 1000;
        HalfGiantThrowTuningRevision = 1;
        return true;
    }

    internal bool MigrateHalfGiantWading()
    {
        if (HalfGiantWadingRevision >= 1)
        {
            return false;
        }
        if (HalfGiantWadingSpeedFactor == 1.2)
        {
            HalfGiantWadingSpeedFactor = 1.6;
        }
        HalfGiantWadingRevision = 1;
        return true;
    }

    internal bool MigrateFrogWading()
    {
        if (FrogWadingRevision >= 2)
        {
            return false;
        }
        if (FrogWadingRevision < 1 && FrogWadingSpeedFactor == 1.1)
        {
            FrogWadingSpeedFactor = 2.25;
        }
        if (FrogWadingRevision < 2 && FrogSwimLineAboveFeet == 1.05)
        {
            FrogSwimLineAboveFeet = 1.08;
        }
        FrogWadingRevision = 2;
        return true;
    }

    /// <summary>Strength written to ShaderUniforms.NightVisionStrength for goblins. 0.8 matches
    /// vanilla's own definition of "full strength" -- ModSystemNightVision clamps night-vision
    /// goggles' fuel-derived strength to a ceiling of 0.8, never 1.0. See GoblinDarkvisionModSystem for the Math.Max composition.</summary>
    public double GoblinDarkvisionStrength { get; set; } = 0.8;

    // â”€â”€ Fall damage reduction (Goblin) â”€â”€

    /// <summary>Master toggle for the Goblin fall damage reduction. Separate from
    /// EnableFallDamageReduction (Elf) so either race's reduction can be tuned/disabled
    /// independently even though both share the same FallDamagePatch prefix.</summary>
    public bool EnableGoblinFallDamageReduction { get; set; } = true;

    /// <summary>Fraction of fall damage removed for Goblins, e.g. 0.5 = 50% less fall damage.</summary>
    public double GoblinFallDamageReductionFactor { get; set; } = 0.5;

    // â”€â”€ Goblin dig speed (Phase G2) â”€â”€

    /// <summary>DORMANT: GoblinDigModifierBehavior is re-homed to src/BugRace/ and no longer
    /// registered, so this flag currently has no effect. Left in place so existing
    /// rfmechanics.json installs don't drop the key. Was: master toggle for the Goblin bare-hand
    /// dig bonus on Soil/Sand/Gravel-tier blocks via vanilla's GetMiningSpeedModifier extension point.</summary>
    public bool EnableGoblinDigBonus { get; set; } = true;

    /// <summary>Goblin bare-hand dig rate on diggable earth (replaces the vanilla implicit 1.0
    /// flat rate). 8.0 beats the fastest (steel) shovel on every material, not just a "plausible" mid-tier shovel.</summary>
    public double GoblinBareHandDigRate { get; set; } = 8.0;

    /// <summary>Master toggle for the Goblin stone-mining penalty. Shares MiningSpeedPatch's
    /// postfix with the Dwarf depth/altitude bonus (sequential trait checks, one player is
    /// only ever one race, same coexistence shape as FallDamagePatch).</summary>
    public bool EnableGoblinStonePenalty { get; set; } = true;

    /// <summary>Multiplier applied to GetMiningSpeed's result for goblins mining Ore/Stone
    /// material, any tool. 0.4 = 60% slower ("editing a squat is tolerable, excavation is
    /// tedious" -- roughly 2.5x slower across every pick tier).</summary>
    public double GoblinStoneMiningFactor { get; set; } = 0.4;

    public bool EnableGoblinMiningClutterExempt { get; set; } = true;

    public string[] GoblinMiningExemptCodePrefixes { get; set; } = new string[1] { "clutter" };

    // â”€â”€ Goblin climbing (Phase G2) â”€â”€

    public bool EnableGoblinFreeHandClimbing { get; set; } = true;

    public double GoblinFreeHandOneHandWallSpeedFactor { get; set; } = 0.5;

    /// <summary>Master toggle for Goblin raw-rock climbing (GoblinClimbingPatch). Independent
    /// of EnableGoblinTreeClimbing -- either match group can be disabled without the other.</summary>
    public bool EnableGoblinRockClimbing { get; set; } = true;

    /// <summary>Master toggle for the Ctrl+H Clamber stance gate on Goblin wall climbing. False
    /// removes the gate (wall climbing reverts to always-on) rather than disabling climbing; use
    /// EnableGoblinRockClimbing for that. Tree trunks are never gated, matching the Elf.</summary>
    public bool EnableGoblinClamberStance { get; set; } = true;

    public bool EnableGoblinClamberStepDown { get; set; } = true;

    public int GoblinClamberStepDownMinDrop { get; set; } = 2;

    /// <summary>Master toggle for Goblin tree climbing (same shared living-trunk classifier as
    /// Elf's TreeClimbingPatch, parallel implementation in GoblinClimbingPatch). Independent of
    /// EnableGoblinRockClimbing.</summary>
    public bool EnableGoblinTreeClimbing { get; set; } = true;

    public bool EnableGoblinDaggerFreeHand { get; set; } = true;

    public bool EnableGoblinTreeClimbStanceOnly { get; set; } = true;

    /// <summary>Code.Path prefixes treated as climbable rock/masonry for goblins. Split by
    /// texture roughness, not material: raw rock, worked stone/brick masonry, and ore veins
    /// are all rough enough to grip. Polished stone, quartz, tile, glass, and loose material
    /// (gravel/sand) are excluded by not matching any of these, as are non-full-cube shapes
    /// (slabs/stairs/course/grating). Config-driven so a modded rock-alike block can be added
    /// without a code change.</summary>
    public string[] GoblinRockClimbCodePrefixes { get; set; } = new string[18]
    {
        "rock-", "crackedrock-", "meteorite-", "stalagsection-", "cobblestone-", "mossycobblestone-", "lichencobblestone-", "stonebricks-", "agedstonebricks-", "crackedstonebricks-",
        "mossystonebricks-", "lichenstonebricks-", "claybricks-", "drystone-", "mudbrick-", "peatbrick", "refractorybricks", "ore-"
    };

    /// <summary>Master toggle for Goblin dry-earth climbing. Independent of the rock and tree
    /// toggles, matching the existing split.</summary>
    public bool EnableGoblinEarthClimbing { get; set; } = true;

    /// <summary>Dry earth Code.Paths treated as climbable for goblins: bare and packed earth plus
    /// ground cover. Unlike GoblinRockClimbCodePrefixes' raw prefixes, an entry here matches the
    /// bare code OR that code plus a variant suffix ("cob" hits cob but not cobblestone/cobbleskull,
    /// which a raw "cob" prefix would wrongly drag in). Sand, gravel, dirty/muddy/sludgy gravel,
    /// farmland, raw clay and peat stay unclimbable by not being listed.</summary>
    public string[] GoblinEarthClimbCodes { get; set; } = new[]
    {
        "soil", "packeddirt", "drypackeddirt", "bonysoil", "cob", "forestfloor"
    };

    /// <summary>Master toggle for wrapping around outside (convex) corners. False restores the
    /// pre-M5 four-orthogonal-neighbour scan exactly, including its fixed north-first face pick.</summary>
    public bool EnableGoblinCornerTraversal { get; set; } = true;

    /// <summary>Physics ticks gravity stays suspended after the held face disappears, while the
    /// diagonal scan looks for the wall around the corner. Physics is 1/30s, so 6 is ~0.2s --
    /// long enough to wrap a convex corner at walking speed, short enough that a real fall still
    /// reads as immediate. Zero disables the window, which also disables the diagonal scan.</summary>
    public int GoblinCornerGraceTicks { get; set; } = 6;

    public bool EnableGoblinWallLeap { get; set; } = true;

    public double GoblinWallLeapUp { get; set; } = 0.15;

    public double GoblinWallLeapForward { get; set; } = 0.14;

    public double GoblinWallLeapPitchUpRange { get; set; } = 0.05;

    public double GoblinWallLeapMaxPitchDegrees { get; set; } = 45.0;

    public double GoblinWallLeapCooldownSeconds { get; set; } = 3.0;

    public int GoblinWallLeapGripReleaseMs { get; set; } = 400;

    public double GoblinWallLeapStrikeWindowSeconds { get; set; } = 1.0;

    /// <summary>One-time repair of rock prefixes that matched no 1.22.6 block.</summary>
    public int GoblinClimbRevision { get; set; }

    /// <summary>Only rewrites the four entries verified dead against the 1.22.6 assets, leaving any
    /// other customization alone: "mossybrick-"/"lichenbrick-" (real codes are mossystonebricks /
    /// lichenstonebricks), "peatbrick-" and "refractorybrick-" (real codes are bare peatbrick and
    /// plural refractorybricks, so neither ever matched with the trailing dash).</summary>
    internal bool MigrateGoblinClimb()
    {
        if (GoblinClimbRevision >= 2)
        {
            return false;
        }
        GoblinClimbRevision = 2;
        string[] goblinRockClimbCodePrefixes = GoblinRockClimbCodePrefixes;
        if (goblinRockClimbCodePrefixes == null)
        {
            return true;
        }
        bool result = false;
        for (int i = 0; i < goblinRockClimbCodePrefixes.Length; i++)
        {
            string text = RepairClimbPrefix(goblinRockClimbCodePrefixes[i]);
            if (!(text == goblinRockClimbCodePrefixes[i]))
            {
                goblinRockClimbCodePrefixes[i] = text;
                result = true;
            }
        }
        return result;
    }

    private static string RepairClimbPrefix(string prefix)
    {
        switch (prefix)
        {
        case "mossybrick-":
        case "mossystonebricks":
            return "mossystonebricks-";
        case "lichenbrick-":
        case "lichenstonebricks":
            return "lichenstonebricks-";
        case "peatbrick-":
            return "peatbrick";
        case "refractorybrick-":
            return "refractorybricks";
        default:
            return prefix;
        }
    }

    internal bool MigrateGoblinAlwaysDetect()
    {
        if (GoblinAlwaysDetectRevision >= 1)
        {
            return false;
        }
        if (GoblinScoutingContactRevealRange != 2.0)
        {
            GoblinAlwaysDetectBlocks = GoblinScoutingContactRevealRange;
        }
        GoblinAlwaysDetectRevision = 1;
        return true;
    }

    internal bool MigrateGoblinStealth()
    {
        bool result = false;
        if (GoblinStealthRevision < 1)
        {
            if (GoblinDarkRangeCrouched == 1.0)
            {
                GoblinDarkRangeCrouched = 1.5;
            }
            if (GoblinDarkRangeSprinting == 7.0)
            {
                GoblinDarkRangeSprinting = 9.0;
            }
            if (GoblinScoutingDrifterFamilyCodes != null && GoblinScoutingDrifterFamilyCodes.Length == 3 && GoblinScoutingDrifterFamilyCodes[0] == "drifter" && GoblinScoutingDrifterFamilyCodes[1] == "shiver" && GoblinScoutingDrifterFamilyCodes[2] == "bowtorn")
            {
                GoblinScoutingDrifterFamilyCodes = new string[5] { "drifter", "shiver", "bowtorn", "bell", "bellmini" };
            }
            GoblinStealthRevision = 1;
            result = true;
        }
        if (GoblinStealthRevision < 2)
        {
            if (GoblinRevealSeconds == 8.0)
            {
                GoblinRevealSeconds = 30.0;
            }
            GoblinStealthRevision = 2;
            result = true;
        }
        if (GoblinStealthRevision < 3)
        {
            if (GoblinScoutingSneakSpeedBonus == 0.4)
            {
                GoblinScoutingSneakSpeedBonus = 0.0;
            }
            if (GoblinScoutingDarknessWalkSpeedBonus == 0.3)
            {
                GoblinScoutingDarknessWalkSpeedBonus = 0.0;
            }
            GoblinStealthRevision = 3;
            result = true;
        }
        return result;
    }

    internal bool MigrateGoblinBuild2()
    {
        bool result = false;
        if (GoblinBuild2Revision < 1)
        {
            if (GoblinSkitterSeconds == 1.5)
            {
                GoblinSkitterSeconds = 3.0;
            }
            if (GoblinScatterSeconds == 2.0)
            {
                GoblinScatterSeconds = 3.0;
            }
            if (GoblinDropStrikeWindowSeconds == 0.5)
            {
                GoblinDropStrikeWindowSeconds = 1.0;
            }
            if (GoblinSunSizzleVolume == 0.35)
            {
                GoblinSunSizzleVolume = 0.15;
            }
            GoblinBuild2Revision = 1;
            result = true;
        }
        return result;
    }

    internal bool MigrateGoblinBuild3()
    {
        bool result = false;
        if (GoblinBuild3Revision < 1)
        {
            if (GoblinSunSizzleVolume == 0.15)
            {
                GoblinSunSizzleVolume = 0.05;
            }
            if (GoblinScavengerRange == 24.0)
            {
                GoblinScavengerRange = 12.0;
            }
            if (string.Equals(GoblinCoatDripColor, "#E6223014", StringComparison.OrdinalIgnoreCase))
            {
                GoblinCoatDripColor = "#E614220E";
            }
            if (GoblinCoatDripRate == 3.0)
            {
                GoblinCoatDripRate = 1.5;
            }
            if (GoblinCoatDripLifeSeconds == 0.9)
            {
                GoblinCoatDripLifeSeconds = 0.65;
            }
            GoblinBuild3Revision = 1;
            result = true;
        }
        return result;
    }

    internal bool MigrateGoblinBuild4()
    {
        bool result = false;
        if (GoblinBuild4Revision < 1)
        {
            if (GoblinRotFliesSize == 0.035)
            {
                GoblinRotFliesSize = 0.15;
            }
            if (GoblinScoutingSneakSpeedBonus == 0.0)
            {
                GoblinScoutingSneakSpeedBonus = 0.48;
            }
            GoblinBuild4Revision = 1;
            result = true;
        }
        return result;
    }

    internal bool MigrateGoblinBuild6()
    {
        bool result = false;
        if (GoblinBuild6Revision < 1)
        {
            if (GoblinNightBuzzRange == 12.0)
            {
                GoblinNightBuzzRange = 24.0;
            }
            GoblinBuild6Revision = 1;
            result = true;
        }
        return result;
    }

    internal bool MigrateOrcBuild1()
    {
        if (OrcBuild1Revision >= 1)
        {
            return false;
        }
        if (BandSizes != null)
        {
            if (BandSizes.Standard == 1.12)
            {
                BandSizes.Standard = 1.15;
            }
            if (BandSizes.Bulky == 1.28)
            {
                BandSizes.Bulky = 1.3;
            }
        }
        if (HungerRateMult != null)
        {
            if (HungerRateMult.Standard == 1.3)
            {
                HungerRateMult.Standard = 1.0;
            }
            if (HungerRateMult.Bulky == 1.8)
            {
                HungerRateMult.Bulky = 1.0;
            }
        }
        if (MaxHpExtraPoints != null && MaxHpExtraPoints.Lean == -1.0)
        {
            MaxHpExtraPoints.Lean = 0.0;
        }
        if (RangedAccDelta != null && RangedAccDelta.Bulky == -0.15)
        {
            RangedAccDelta.Bulky = 0.0;
        }
        OrcBuild1Revision = 1;
        return true;
    }

    internal bool MigrateOrcBuild2()
    {
        if (OrcBuild2Revision >= 1)
        {
            return false;
        }
        if (OrcFrenzyBreathSound == "feverstonewilds:sounds/direwolf/direwolf-growl")
        {
            OrcFrenzyBreathSound = "game:sounds/creature/bear/growl1";
        }
        if (OrcStomachGrowlSound == "feverstonewilds:sounds/horse/horseeating")
        {
            OrcStomachGrowlSound = "rfmechanics:sounds/orc/stomach-growl-1";
        }
        if (HazeBloodedDensity == 1.0)
        {
            HazeBloodedDensity = 0.0;
        }
        OrcBuild2Revision = 1;
        return true;
    }

    internal bool MigrateOrcBuild2Fix()
    {
        if (OrcBuild2FixRevision >= 1)
        {
            return false;
        }
        if (OrcSharedCarcassSeconds == 60.0)
        {
            OrcSharedCarcassSeconds = 20.0;
        }
        if (OrcBiggestPreyMinVolume == 1.4)
        {
            OrcBiggestPreyMinVolume = 2.0;
        }
        if (RendStandardMaxVolume == 2.0)
        {
            RendStandardMaxVolume = 2.1;
        }
        OrcBuild2FixRevision = 1;
        return true;
    }

    internal bool MigrateOrcDev10Fix()
    {
        if (OrcDev10FixRevision >= 1)
        {
            return false;
        }
        if (OrcBiggestPreyMinVolume == 2.0)
        {
            OrcBiggestPreyMinVolume = 1.7;
        }
        if (OrcBiggestPreyCodes != null && OrcBiggestPreyCodes.Length == 1 && OrcBiggestPreyCodes[0] == "game:bear-*")
        {
            OrcBiggestPreyCodes = new string[0];
        }
        OrcDev10FixRevision = 1;
        return true;
    }

    internal bool MigrateGoblinPanStart()
    {
        if (GoblinPanStartRevision >= 1)
        {
            return false;
        }
        RaceStartLevelRow[] array = RaceStartLevels ?? new RaceStartLevelRow[0];
        bool flag = false;
        RaceStartLevelRow[] array2 = array;
        foreach (RaceStartLevelRow raceStartLevelRow in array2)
        {
            if (raceStartLevelRow != null && string.Equals(raceStartLevelRow.Race, "Goblin", StringComparison.OrdinalIgnoreCase) && string.Equals(raceStartLevelRow.Domain, "PAN", StringComparison.OrdinalIgnoreCase))
            {
                flag = true;
            }
        }
        if (!flag)
        {
            RaceStartLevelRow[] array3 = new RaceStartLevelRow[array.Length + 1];
            Array.Copy(array, array3, array.Length);
            array3[array.Length] = new RaceStartLevelRow
            {
                Race = "Goblin",
                Domain = "PAN",
                Level = 5
            };
            RaceStartLevels = array3;
        }
        GoblinPanStartRevision = 1;
        return true;
    }

    // â”€â”€ Goblin tunnel speed (Phase G2) â”€â”€

    /// <summary>Master toggle for the goblin tunnel-speed walkspeed bonus.</summary>
    public bool EnableGoblinTunnelSpeed { get; set; } = true;

    /// <summary>Tick cadence, in seconds, for RFGoblinTunnelBehavior's earth-check scan.</summary>
    public double GoblinTunnelTickInterval { get; set; } = 3.0;

    /// <summary>Walkspeed bonus applied while a goblin is under diggable earth (ceiling within 1-2 blocks overhead), Stats.Set source "tunneling". Still being tuned.</summary>
    public double GoblinTunnelSpeedBonus { get; set; } = 0.15;

    /// <summary>Minimum change in the computed tunneling walkspeed value before it is
    /// re-written via Stats.Set. Mirrors TreeProximityStatWriteThreshold -- avoids
    /// per-tick sync writes.</summary>
    public double GoblinTunnelStatWriteThreshold { get; set; } = 0.02;

    public bool EnableGoblinDodgeRaceGate { get; set; } = true;

    public string[] GoblinDodgeRaces { get; set; } = new string[2] { "goblin", "elf" };

    public string[] GoblinDaggerCodes { get; set; } = new string[5] { "tag:dagger", "tool:Knife", "igniscustomstuff:bf-dagger-", "weaponpacka:spikedagger-", "weaponpacka:harvestknife-" };

    // â”€â”€ Goblin scouting (local trial) â”€â”€

    public bool EnableGoblinScouting { get; set; } = true;

    public string[] GoblinScoutingDrifterFamilyCodes { get; set; } = new string[5] { "drifter", "shiver", "bowtorn", "bell", "bellmini" };

    public string[] GoblinScoutingRangedRotFamilyCodes { get; set; } = new string[1] { "bowtorn" };

    public string[] GoblinScoutingAnimalFamilyCodes { get; set; } = new[] { "bear", "hyena", "wolf" };

    public bool EnableGoblinSmallAnimalsFightBack { get; set; } = true;

    public string[] GoblinSmallAnimalCodes { get; set; } = new string[5] { "game:fox-*-adult-*", "game:raccoon-*-adult-*", "viverridae:viverridae-adult-*", "viverridae:nandiniidae-adult-*", "thylacinidae:dasyuridae-adult-*" };

    public string[] GoblinSmallAnimalRaces { get; set; } = new string[1] { "Goblin" };

    public double GoblinSmallAnimalChanceFactor { get; set; } = 1.5;

    public double GoblinSmallAnimalChanceCap { get; set; } = 0.95;

    public int GoblinScoutingMaxAmbientLight { get; set; } = 4;

    public double GoblinScoutingCrouchedDarkGroundFactor { get; set; } = 0.15;
    public double GoblinScoutingEmptyHandWallClimbFactor { get; set; } = 0.25;
    public double GoblinScoutingOneHandWallClimbFactor { get; set; } = 0.35;
    public double GoblinScoutingStandingFactor { get; set; } = 0.35;
    public double GoblinScoutingSprintingFactor { get; set; } = 0.50;
    public double GoblinScoutingAnimalFactor { get; set; } = 0.70;

    public double GoblinDarkRangeCrouched { get; set; } = 1.5;

    public double GoblinDarkRangeEmptyHandClimb { get; set; } = 3.0;

    public double GoblinDarkRangeStanding { get; set; } = 5.0;

    public double GoblinDarkRangeSprinting { get; set; } = 9.0;

    public double GoblinDarkRangeRangedCrouched { get; set; } = 2.0;

    public double GoblinDarkRangeRangedEmptyHandClimb { get; set; } = 4.0;

    public double GoblinDarkRangeRangedStanding { get; set; } = 8.0;

    public double GoblinDarkRangeRangedSprinting { get; set; } = 20.0;

    public double GoblinScoutingSneakSpeedBonus { get; set; } = 0.48;

    public double GoblinScoutingDarknessWalkSpeedBonus { get; set; }

    public bool EnableGoblinDarkCrawl { get; set; } = true;

    public double GoblinDarkCrawlSpeedFactor { get; set; } = 1.5;

    public double GoblinScoutingMovementTickInterval { get; set; } = 0.25;
    public double GoblinScoutingStatWriteThreshold { get; set; } = 0.02;

    // Contact detection remains neutral to avoid hostility resets during close combat.
    public double GoblinScoutingContactRevealRange { get; set; } = 2.0;

    public double GoblinRevealSeconds { get; set; } = 30.0;

    public double GoblinSightRevealSeconds { get; set; } = 8.0;

    public bool EnableGoblinScatter { get; set; } = true;

    public double GoblinScatterSelfSpeedBonus { get; set; } = 0.3;

    public double GoblinScatterAllySpeedBonus { get; set; } = 0.15;

    public double GoblinScatterSeconds { get; set; } = 3.0;

    public double GoblinScatterAllyRange { get; set; } = 8.0;

    public bool EnableGoblinDarkReveal { get; set; } = true;

    public double GoblinDarkRevealSeconds { get; set; } = 15.0;

    public bool EnableGoblinNest { get; set; } = true;

    public int GoblinNestClutterCount { get; set; } = 6;

    public int GoblinNestRadius { get; set; } = 8;

    public string[] GoblinNestBlindCodes { get; set; } = new string[3] { "drifter", "shiver", "bowtorn" };

    public bool EnableGoblinNestDropsChase { get; set; } = true;

    public bool EnableGoblinPlacedClutterNest { get; set; } = true;

    public double GoblinNestFlySpeedFactor { get; set; } = 0.35;

    public double GoblinNestFlyHeight { get; set; } = 0.15;

    public bool EnableGoblinSkitter { get; set; } = true;

    public double GoblinSkitterSpeedBonus { get; set; } = 0.3;

    public double GoblinSkitterSeconds { get; set; } = 3.0;

    public double GoblinSkitterCooldownSeconds { get; set; } = 10.0;

    public bool GoblinSkitterAttackersOnly { get; set; } = true;

    public double GoblinMaxStealth { get; set; } = 0.95;

    public double GoblinAlwaysDetectBlocks { get; set; } = 1.5;

    public int GoblinAlwaysDetectRevision { get; set; }

    public double GoblinRotSmellRangeFactor { get; set; } = 0.5;

    public int GoblinStealthRevision { get; set; }

    public int GoblinBuild2Revision { get; set; }

    public int GoblinBuild3Revision { get; set; }

    public int GoblinBuild4Revision { get; set; }

    public int GoblinBuild6Revision { get; set; }

    public int OrcBuild1Revision { get; set; }

    public bool EnableOrcBloodedFear { get; set; } = true;

    public double OrcBloodedFleeRangeMul { get; set; } = 1.5;

    public double OrcBloodedBearFleeChance { get; set; } = 0.5;

    public int OrcBuild2Revision { get; set; }

    public int OrcBuild2FixRevision { get; set; }

    public int OrcDev10FixRevision { get; set; }

    public int GoblinPanStartRevision { get; set; }

    /// <summary>DORMANT: GoblinSpitPackingPatch is re-homed to src/BugRace/ and its Harmony
    /// attributes are commented out, so this flag currently has no effect. Left in place so
    /// existing rfmechanics.json installs don't drop the key. Was: master toggle for the
    /// spit-packed earth conversion (Soil -&gt; packeddirt, Sand/Gravel -&gt; this mod's spitpacked{family} blocktypes).</summary>
    public bool EnableGoblinSpitPacking { get; set; } = true;

    // â”€â”€ Goblin rot aura (Phase G3) â”€â”€

    /// <summary>Master toggle for the rot aura (spoilage acceleration, larder hold, and crop
    /// stunting -- Tasks 1-3 of the Phase G3 rebuild that replaced spit-packed earth).</summary>
    public bool EnableGoblinRotAura { get; set; } = true;

    /// <summary>Master toggle for sweeping nearby players' carried inventory (hotbar and worn
    /// backpack contents), independent of EnableGoblinRotAura's own placed-container sweep so
    /// carried-inventory sweeping can be disabled without disabling the container sweep.</summary>
    public bool EnableGoblinRotAuraCarriedInventory { get; set; } = true;

    /// <summary>Throttle interval (seconds) for the aura sweep, same accum-field pattern as
    /// every other rfmechanics behavior. Matches vanilla's own 1.5-3s precedent for comparable
    /// radius scans (BlockVicinityCondition, EntityBehaviorBodyTemperature).</summary>
    public double GoblinRotAuraTickInterval { get; set; } = 2.0;

    /// <summary>Minimum active horizontal radius. Zero aura is an explicit state, not a radius-floor setting.</summary>
    public int GoblinRotAuraRadiusMin { get; set; } = 1;

    /// <summary>Literal rot adds this fraction of the 1-15 block radius range per completed bite.</summary>
    public double GoblinRotAuraPerRot { get; set; } = 0.15;
    public double GoblinRotAuraNarrowAfterDays { get; set; } = 2.0;
    public double GoblinRotAuraClearAfterDays { get; set; } = 3.0;

    /// <summary>One-time migration of known pre-abstention defaults, preserving custom values.</summary>
    public int GoblinAuraRevision { get; set; }

    internal bool MigrateGoblinAura()
    {
        if (GoblinAuraRevision >= 4)
        {
            return false;
        }
        if (GoblinAuraRevision < 1)
        {
            if (GoblinRotAuraRadiusMin == 4)
            {
                GoblinRotAuraRadiusMin = 1;
            }
            if (GoblinRotFliesCountMin == 10)
            {
                GoblinRotFliesCountMin = 12;
            }
            if (GoblinRotFliesCountMax == 150)
            {
                GoblinRotFliesCountMax = 64;
            }
            if (GoblinRotFliesSize == 0.08)
            {
                GoblinRotFliesSize = 0.09;
            }
            if (GoblinRotFliesLagSeconds == 2.0)
            {
                GoblinRotFliesLagSeconds = 0.65;
            }
            if (GoblinSpitFliesSize == 0.075 || GoblinSpitFliesSize == 0.15)
            {
                GoblinSpitFliesSize = 0.12;
            }
            if (GoblinSpitFliesRadius == 4.5)
            {
                GoblinSpitFliesRadius = 0.8;
            }
            if (GoblinSpitFliesRetargetSeconds == 0.3 || GoblinSpitFliesRetargetSeconds == 2.0)
            {
                GoblinSpitFliesRetargetSeconds = 1.8;
            }
        }
        if (GoblinAuraRevision < 2)
        {
            if (GoblinRotFliesSize == 0.09)
            {
                GoblinRotFliesSize = 0.035;
            }
            if (GoblinSpitFliesSize == 0.12)
            {
                GoblinSpitFliesSize = 0.045;
            }
            if (GoblinRotFliesSpeed == 0.65)
            {
                GoblinRotFliesSpeed = 0.12;
            }
        }
        if (GoblinAuraRevision < 3)
        {
            if (GoblinSpitFliesSize == 0.045)
            {
                GoblinSpitFliesSize = 0.06;
            }
            if (GoblinSpitFliesRadius == 0.8)
            {
                GoblinSpitFliesRadius = 1.1;
            }
            if (GoblinSpitFliesRetargetSeconds == 1.8)
            {
                GoblinSpitFliesRetargetSeconds = 0.6;
            }
        }
        if (GoblinRotAuraRadiusMax == 15)
        {
            GoblinRotAuraRadiusMax = 8;
        }
        GoblinAuraRevision = 4;
        return true;
    }

    internal bool MigrateChunkScar()
    {
        if (ChunkScarRevision >= 1)
        {
            return false;
        }
        if (ChunkScarTrackingEnabled)
        {
            ChunkScarTrackingEnabled = false;
        }
        ChunkScarRevision = 1;
        return true;
    }

    /// <summary>Horizontal radius ceiling -- the wide/rot-fed end of Task 4's range, and the
    /// approved sweep-cost cap (~6,700 positions/sweep at the matching VerticalHalfExtent).</summary>
    public int GoblinRotAuraRadiusMax { get; set; } = 8;

    /// <summary>Vertical clamp (+/-V) on the sweep, keeping it a flattened cylinder rather than
    /// a full cube -- most of the horizontal reach without the Y-axis cost.</summary>
    public int GoblinRotAuraVerticalHalfExtent { get; set; } = 3;

    /// <summary>Potency ceiling. Wide radii retain the historical 16/radius-squared scaling; narrow radii are capped.</summary>
    public double GoblinRotAuraIntensityAtMinRadius { get; set; } = 1.0;

    /// <summary>The aura advances spoilage at this multiple of the item's own normal (vanilla,
    /// unaided) rate -- e.g. 3.0 reaches the hold ceiling about 3x faster than sitting untouched.
    /// Derived live each sweep from world.Calendar.SpeedOfTime * CalendarSpeedMul, not a
    /// hardcoded 30, so it tracks CalendarSpeedMul if a server changes it. See
    /// GoblinRotAuraBehavior.AccelerateSlots for why the aura only adds (RateMultiplier - 1)
    /// worth of extra calendar-hours per sweep, not the full multiplier.</summary>
    public double GoblinRotAuraRateMultiplier { get; set; } = 3.0;

    /// <summary>Ceiling on TransitionLevel the aura will ever push a stack to -- food degrades
    /// toward "about to spoil" but the aura alone never fully destroys it (larder hold).
    /// Maps linearly and exactly to the tooltip's displayed spoilage percentage (TransitionLevel
    /// == HoldFraction at the hold ceiling) -- 0.85 displays as "85%".</summary>
    public double GoblinRotAuraHoldFraction { get; set; } = 0.85;

    /// <summary>Minimum ACCELERATION delta (hours) before a SetTransitionState+MarkDirty write
    /// happens -- write-avoidance only, never gates the hold-ceiling write-back. Sized against
    /// the worst case: at RadiusMax/min Intensity (RadiusMin^2/RadiusMax^2 = 16/225 = 0.071),
    /// max achievable delta is BaseDeltaHoursPerSweep * 1.0 * 0.071 ~= 0.036 hours -- this must
    /// stay comfortably below that or every wide/rot-fed goblin's acceleration silently zeroes
    /// out.</summary>
    public double GoblinRotAuraWriteThresholdHours { get; set; } = 0.01;

    /// <summary>Phase G3 hold-creep fix: past the hold ceiling, food no longer parks there
    /// forever -- the delta becomes the normal computed per-sweep delta multiplied by this
    /// factor, so it keeps crawling (very slowly) toward fully spoiled instead of hard-clamping.
    /// 0.05 = 5% of the normal accelerated-phase rate. See GoblinRotAuraBehavior.AccelerateSlots'
    /// hold-creep block.</summary>
    public double GoblinRotAuraHoldCreepFactor { get; set; } = 0.05;

    /// <summary>Absolute floor (in-game hours) under GoblinRotAuraHoldCreepFactor's computed
    /// delta. Without it, a low-intensity (rot-fed, wide-slow) goblin's creep delta shrinks
    /// toward zero along with its intensity and effectively reproduces the old hard clamp --
    /// this guarantees a minimum crawl regardless of intensity. 0.001h (~3.6 real seconds'
    /// worth at vanilla calendar defaults) was picked to sit below the accelerated-phase delta
    /// at typical intensities (so it doesn't distort GoblinRotAuraHoldCreepFactor's intended
    /// scaling in the common case) while still bounding worst-case time-to-fully-spoiled to
    /// roughly an hour or two rather than an effectively-unbounded asymptote.</summary>
    public double GoblinRotAuraHoldCreepFloorHours { get; set; } = 0.001;

    /// <summary>Minimum spatial-falloff strength (0..1, one block above the farmland,
    /// independent of Intensity -- see GoblinRotAuraRegistry's doc comment) required to pause
    /// that crop's growth check.</summary>
    public double CropStuntMinStrength { get; set; } = 0.15;

    public bool EnableGoblinSunDecay { get; set; } = true;

    public bool EnableGoblinSunSizzle { get; set; } = true;

    public bool EnableGoblinScavengerSense { get; set; } = true;

    public double GoblinSunProbeSeconds { get; set; } = 2.0;

    public double GoblinSunDecayFactor { get; set; } = 4.0;

    public double GoblinSunSizzleAfterSeconds { get; set; } = 60.0;

    public double GoblinSunSizzleRange { get; set; } = 6.0;

    public double GoblinSunSizzleVolume { get; set; } = 0.05;

    public double GoblinFlyStepDownSeconds { get; set; } = 0.5;

    public string GoblinSunSizzleSound { get; set; } = "game:sounds/environment/fire";

    public string GoblinSunSizzleSpitSound { get; set; } = "game:sounds/sizzle";

    public double GoblinSunSizzleSpitMinSeconds { get; set; } = 4.0;

    public double GoblinSunSizzleSpitMaxSeconds { get; set; } = 9.0;

    public double GoblinSunSizzleSpitPitchMin { get; set; } = 0.8;

    public double GoblinSunSizzleSpitPitchMax { get; set; } = 1.2;

    public double GoblinSunSizzleBedVolume { get; set; }

    public bool EnableGoblinSunSpitLoss { get; set; } = true;

    public double GoblinSunSpitLossSeconds { get; set; } = 30.0;

    public bool EnableGoblinSunSteam { get; set; } = true;

    public double GoblinSunSteamFaintPerSecond { get; set; } = 2.0;

    public double GoblinSunSteamSizzlePerSecond { get; set; } = 8.0;

    public double GoblinSunSteamSize { get; set; } = 0.2;

    public double GoblinSunSteamAlpha { get; set; } = 60.0;

    public double GoblinSunSteamSizzleSize { get; set; } = 0.28;

    public double GoblinSunSteamSizzleAlpha { get; set; } = 110.0;

    public double GoblinScavengerRange { get; set; } = 12.0;

    public int GoblinScavengerVerticalRange { get; set; } = 6;

    public double GoblinScavengerSearchSeconds { get; set; } = 2.0;

    public double GoblinScavengerStillSeconds { get; set; } = 2.0;

    public double GoblinScavengerLeanBlocks { get; set; } = 0.6;

    public bool EnableGoblinScavengerStagger { get; set; } = true;

    public int GoblinScavengerBlocksPerSearch { get; set; } = 2400;

    public double GoblinScavengerReanchorBlocks { get; set; } = 4.0;

    public double GoblinScavengerLeanMinStrength { get; set; } = 0.25;

    public bool EnableGoblinScavengerGather { get; set; } = true;

    public double GoblinScavengerGatherBlocks { get; set; } = 3.0;

    public double GoblinScavengerGatherFraction { get; set; } = 0.3;

    public bool EnableGoblinGnaw { get; set; } = true;

    public double GoblinGnawHoldSeconds { get; set; } = 2.0;

    public double GoblinGnawReach { get; set; } = 3.0;

    public double GoblinGnawMaxVolume { get; set; } = 0.35;

    public double GoblinGnawBoneNoPickupSeconds { get; set; } = 3.0;

    public double GoblinGnawSatiety { get; set; } = 120.0;

    public double GoblinGnawAgeBonusPerHour { get; set; } = 1.5;

    public double GoblinGnawAgeBonusCap { get; set; } = 120.0;

    public string GoblinGnawSound { get; set; } = "game:sounds/player/eat_crunchy";

    public bool EnableGoblinGnawBones { get; set; } = true;

    public bool EnableGoblinPanicRun { get; set; } = true;

    public double GoblinPanicPollSeconds { get; set; } = 0.5;

    public double GoblinPanicScanBlocks { get; set; } = 24.0;

    public double GoblinPanicSpeedGain { get; set; } = 0.18;

    public double GoblinPanicSeconds { get; set; } = 15.0;

    public double GoblinPanicProvokedSeconds { get; set; } = 30.0;

    public double GoblinPanicCooldownSeconds { get; set; } = 60.0;

    public bool EnableGoblinNightBuzz { get; set; } = true;

    public double GoblinNightBuzzRange { get; set; } = 24.0;

    public double GoblinNightBuzzNearVolume { get; set; } = 0.2;

    public double GoblinNightBuzzNearBlocks { get; set; } = 2.0;

    public double GoblinNightBuzzEdgeVolume { get; set; } = 0.05;

    public double GoblinNightBuzzPitch { get; set; } = 1.2;

    public int GoblinNightBuzzMaxTargets { get; set; } = 3;

    public string GoblinNightBuzzSound { get; set; } = "game:sounds/creature/beemob";

    public double GoblinNightBuzzRefreshSeconds { get; set; } = 2.0;

    public double GoblinNightBuzzReferenceDistance { get; set; } = 6.0;

    /// <summary>Master toggle for letting goblins eat game:rot (grants it a minimal
    /// FoodNutritionProperties via GoblinRotEdiblePatch; vanilla and every other player still
    /// see it as inedible).</summary>
    public bool EnableGoblinRotEdible { get; set; } = true;

    /// <summary>Satiety granted when a goblin eats game:rot. Deliberately far below dietsetup's
    /// raw-redmeat grant (30, see dietsetup grants.json) -- this is a survival-floor mechanic,
    /// not a food source.</summary>
    public float GoblinRotEdibleSatiety { get; set; } = 3.0f;

    public bool EnableGoblinMushrooms { get; set; } = true;

    public double GoblinMushroomBurstSeconds { get; set; } = 20.0;

    public double GoblinMushroomHangoverSeconds { get; set; } = 60.0;

    public double GoblinMushroomBurstSpeed { get; set; } = 0.3;

    public double GoblinMushroomHangoverSpeed { get; set; } = -0.15;

    public double GoblinMushroomShakeStrength { get; set; } = 0.12;

    public double GoblinMushroomAimSwayMultiplier { get; set; } = 2.0;

    public double GoblinMushroomDullAlpha { get; set; } = 0.3;

    public bool EnableGoblinMushroomDullShader { get; set; } = true;

    public double GoblinMushroomDullFadeInSeconds { get; set; } = 2.0;

    public double GoblinMushroomDullFadeOutSeconds { get; set; } = 3.0;

    public bool EnableGoblinRegen { get; set; } = true;

    public int GoblinRegenSunLight { get; set; } = 8;

    public int GoblinRegenDarkMaxLight { get; set; } = 4;

    public double GoblinRegenSunMultiplier { get; set; } = 0.5;

    public double GoblinRegenLampMultiplier { get; set; } = 1.0;

    public double GoblinRegenDarkMultiplier { get; set; } = 2.0;

    public double GoblinRegenRotFactor { get; set; } = 0.5;

    public bool EnableGoblinAuraLevelBonuses { get; set; } = true;

    public bool EnableGoblinSharedSmell { get; set; } = true;

    // â”€â”€ Goblin spit charges (rot repair) â”€â”€

    /// <summary>Master toggle for goblin spit charges (GoblinSpitChargeGrantPatch +
    /// RFMechanicsModSystem.RegisterGoblinSpitCommand). A goblin's gut renders decay into a
    /// binding secretion -- eating game:rot grants charges, the shared "rfraceability" hotkey
    /// (as a goblin) spends one to repair whatever's looked at through the same repairState math
    /// vanilla glue uses.</summary>
    public bool EnableGoblinSpitCharges { get; set; } = true;

    /// <summary>Spit charges granted per qualifying game:rot eat (gated the same way
    /// GoblinRotEdiblePatch gates edibility itself: goblin trait + secondsUsed &gt;= 0.95f
    /// completion, see RfGoblinSpitChargeGrantPatch).</summary>
    public int SpitChargesPerRot { get; set; } = 2;

    /// <summary>Max spit charges a goblin can hold. Deliberately kept below the number of
    /// applications needed to fully repair a reparability-6 block (8, at SpitRepairGain 0.125)
    /// so a goblin cannot finish a repair without stopping to eat again -- see SpitRepairGain's
    /// doc comment for the derivation and the known jonaslamp (reparability 4) exception.</summary>
    public int SpitChargeCap { get; set; } = 6;

    /// <summary>Repair applied per spit charge spent, fed into vanilla's own repair formula
    /// unchanged. At reparability 6 (6 of the 7 target blocktypes) this reduces to x1.0, so 8
    /// applications per block against a cap of 6 -- the intended gap. Known accepted exception:
    /// jonaslamp (reparability 4) only needs ~5, under the cap, so it can be fully repaired in a
    /// single load; lowering the global cap to close that gap would cost the other six blocks room instead.</summary>
    public double SpitRepairGain { get; set; } = 0.125;

    public bool EnableGoblinSpitKeyPacket { get; set; } = true;

    public bool EnableGoblinWeaponCoat { get; set; } = true;

    public int GoblinCoatHits { get; set; } = 5;

    public bool EnableGoblinBladeClean { get; set; } = true;

    public int GoblinBladeCleanCooldownMs { get; set; } = 500;

    public int GoblinBladeCleanPuffCount { get; set; } = 10;

    public int[] GoblinBladeCleanPuffColorRgb { get; set; } = new int[3] { 45, 50, 20 };

    public bool GoblinCoatTopUp { get; set; }

    public bool EnableGoblinThrownCoat { get; set; } = true;

    public bool EnableGoblinCoatOffhandCue { get; set; } = true;

    public double GoblinCoatDripRate { get; set; } = 1.5;

    public int[] GoblinCoatDripColorRgb { get; set; } = new int[3] { 120, 150, 40 };

    public double GoblinCoatDripLifeSeconds { get; set; } = 0.65;

    public bool EnableGoblinRotFlyCue { get; set; } = true;

    public double GoblinRotFlySizeMin { get; set; } = 0.06;

    public double GoblinRotFlySizeMax { get; set; } = 0.084;

    public bool EnableGoblinCoatDrip { get; set; } = true;

    public string GoblinCoatDripColor { get; set; } = "#E614220E";

    public double GoblinCoatDripSizeBlocks { get; set; } = 0.045;

    public double GoblinCoatDripBurstChance { get; set; } = 0.25;

    public double GoblinCoatDripBurstGapSeconds { get; set; } = 0.12;

    public double GoblinCoatDripBladeStart { get; set; } = 0.25;

    public double GoblinCoatDripBladeBlocks { get; set; } = 0.7;

    public float[] GoblinCoatDripFpStart { get; set; } = new float[3] { 0.22f, -0.22f, 0.5f };

    public float[] GoblinCoatDripFpEnd { get; set; } = new float[3] { 0.16f, 0.05f, 0.75f };

    public bool GoblinCoatDripFpTipOnly { get; set; } = true;

    // â”€â”€ Goblin rot flies (Phase G4) â”€â”€

    /// <summary>Enable the ambient voxel fly population. Does not disable aura consumption or gameplay effects.</summary>
    public bool EnableGoblinRotFlies { get; set; } = true;

    /// <summary>One persistent winged fly per spit charge, independent of aura activity.</summary>
    public bool EnableGoblinSpitFlies { get; set; } = true;

    /// <summary>Legacy literal-rot fly history half-life; used by the retained compatibility credit writer, not current visuals.</summary>
    public double GoblinRotFliesHalfLifeHours { get; set; } = 48.0;

    /// <summary>Legacy fly-history credit per literal rot. Current aura gain is GoblinRotAuraPerRot.</summary>
    public double GoblinRotFliesPerRot { get; set; } = 0.34;

    /// <summary>Legacy fly-history cap, also used to normalize old saves during one-time aura migration.</summary>
    public double GoblinRotFliesCap { get; set; } = 5.0;

    /// <summary>Ambient fly target at the one-block stage, scaled down during the final recovery day.</summary>
    public int GoblinRotFliesCountMin { get; set; } = 12;

    /// <summary>Ambient fly target at maximum aura level, before camera/distance/global budget culling.</summary>
    public int GoblinRotFliesCountMax { get; set; } = 64;

    /// <summary>Voxel aura fly body width in blocks, close to More Bugs' ordinary fly scale.</summary>
    public double GoblinRotFliesSize { get; set; } = 0.15;

    /// <summary>Independent world-space drift in blocks/second; no inherited player velocity.</summary>
    public double GoblinRotFliesSpeed { get; set; } = 0.12;
    public double GoblinRotFliesOpacityMin { get; set; } = 0.2;
    public double GoblinRotFliesOpacityMax { get; set; } = 0.65;
    public double GoblinRotFliesCameraClearance { get; set; } = 0.8;
    public int GoblinRotFliesRenderCap { get; set; } = 256;

    /// <summary>Legacy following time constant, unused by world-space flies.</summary>
    public double GoblinRotFliesLagSeconds { get; set; } = 0.65;

    /// <summary>Mean fly lifetime in seconds, individually varied by +/-25 percent with smooth fades.</summary>
    public double GoblinRotFliesLifeSeconds { get; set; } = 2.0;

    /// <summary>Range, in blocks, for both fly populations' goblin scan (Step 5) -- shared so aura
    /// and spit flies iterate the same goblin set.</summary>
    public double GoblinRotFliesRange { get; set; } = 32.0;

    /// <summary>Full width of the original winged sprite quad. Visible body/wings occupy part of that width.</summary>
    public double GoblinSpitFliesSize { get; set; } = 0.06;

    /// <summary>Charge fly cruise speed, varied 0.65-1.35x per maneuver; independent of ambient drift.</summary>
    public double GoblinSpitFliesSpeed { get; set; } = 2.2;

    /// <summary>Close-body flight target radius, independent of the aura radius.</summary>
    public double GoblinSpitFliesRadius { get; set; } = 1.1;

    public bool EnableGoblinHaze { get; set; } = true;

    public double GoblinHazePerSquareBlock { get; set; } = 1.2;

    public int GoblinHazeMaxCount { get; set; } = 256;

    public double GoblinHazeSize { get; set; } = 0.035;

    public double GoblinHazeDriftSpeed { get; set; } = 0.12;

    /// <summary>Maximum charge-fly vertical range, also limited by the actual goblin body height.</summary>
    public double GoblinSpitFliesVerticalExtent { get; set; } = 0.45;

    /// <summary>Average interval between independent charge-fly course changes.</summary>
    public double GoblinSpitFliesRetargetSeconds { get; set; } = 0.6;

    public bool EnableGoblinFester { get; set; } = true;

    public double GoblinFesterSeconds { get; set; } = 60.0;

    public double GoblinFesterHealFactor { get; set; } = 0.5;

    public double GoblinFesterDropStrikeSeconds { get; set; } = 120.0;

    public bool EnableGoblinFesterSlow { get; set; } = true;

    public double GoblinFesterSlowFactor { get; set; } = 0.7;

    public bool EnableGoblinFesterCue { get; set; } = true;

    public int GoblinFesterFlyCount { get; set; } = 14;

    public double GoblinFesterSwarmScale { get; set; } = 1.6;

    public double GoblinFesterFlyRange { get; set; } = 16.0;

    public double GoblinFesterFlySize { get; set; } = 0.12;

    public double GoblinFesterBuzzRange { get; set; } = 6.0;

    public double GoblinFesterBuzzVolume { get; set; } = 0.08;

    public string GoblinFesterBuzzSound { get; set; } = "game:sounds/creature/beemob";

    public double GoblinFesterBuzzPitch { get; set; } = 1.8;

    public double GoblinFesterBuzzReferenceDistance { get; set; } = 2.0;

    public bool EnableGoblinDropStrike { get; set; } = true;

    public double GoblinDropStrikeBonus { get; set; } = 0.5;

    public double GoblinDropStrikeMinFallBlocks { get; set; } = 3.0;

    public double GoblinDropStrikeWindowSeconds { get; set; } = 1.0;

    public bool EnableGoblinDropStrikeInAir { get; set; } = true;

    // â”€â”€ Elf leaf gathering (Phase G2) â”€â”€

    /// <summary>Master toggle for the Elf leaf self-drop (ElfLeafDropPatch). Appends the
    /// harvested leaves-*/leavesbranchy-* block's own placed/obtainable form to vanilla's
    /// existing treeseed/stick drops -- does not replace them. Closes G1's open
    /// branchy-leaves ingredient-sourcing gap (see notes/goblin-phase-g1-as-built.md).</summary>
    public bool EnableElfLeafGathering { get; set; } = true;

    public int ElfWoodHarvestMinTreeBlocks { get; set; } = 8;

    public double ElfWoodHarvestTreeDays { get; set; } = 2.0;

    public int ElfWoodHarvestChunkBudget { get; set; } = 6;

    public double ElfWoodHarvestChunkRecoverDays { get; set; } = 1.5;

    public bool ElfWoodHarvestWinterPause { get; set; }

    public bool EnableElfCalm { get; set; } = true;

    public double ElfCalmBreakSeconds { get; set; } = 300.0;

    public double ElfCalmShareRadius { get; set; } = 8.0;

    public double ElfCalmShareValue { get; set; } = -0.6;

    public bool EnableElfCalmSitting { get; set; } = true;

    public double ElfCalmSittingRange { get; set; } = 1.0;

    public string[] ElfCalmIgnoredBy { get; set; } = new string[16]
    {
        "game:drifter-*", "game:bowtorn-*", "game:shiver-*", "game:bell-*", "game:bellmini-*", "game:locust-*", "game:eidolon*", "game:erel-*", "feverstonewilds:golem-*", "draconis:dragon-*",
        "draconis:wyvern-*", "draconis:drake-*", "draconisrhinocroma:dragon-*", "dragonology:wyvern-*", "dragonology:stormwingwyvern-*", "fantasycreatures:dragon*"
    };

    public bool EnableElfCalmFleeStop { get; set; } = true;

    public double ElfCalmFleeStopMargin { get; set; } = 2.0;

    public bool EnableElfTreeSong { get; set; } = true;

    public double ElfSongSeconds { get; set; } = 10.0;

    public double ElfSongSpringFactor { get; set; } = 0.75;

    public double ElfSongSummerFactor { get; set; } = 1.0;

    public double ElfSongAutumnFactor { get; set; } = 1.0;

    public double ElfSongWinterFactor { get; set; } = 1.5;

    public bool ElfSongStanceOnly { get; set; } = true;

    public bool EnableElfSongSign { get; set; } = true;

    public int ElfSongSignShimmerRadius { get; set; } = 12;

    public bool EnableElfMoveSong { get; set; } = true;

    public double ElfMoveSongMarkSeconds { get; set; } = 60.0;

    public double ElfMoveSongMarkSongSeconds { get; set; } = 2.0;

    public double ElfMoveSongMoveSongSeconds { get; set; } = 5.0;

    public double ElfMoveSongHintSeconds { get; set; } = 8.0;

    public int ElfMoveSongPlacedReachSpring { get; set; } = 64;

    public int ElfMoveSongPlacedReachSummer { get; set; } = 24;

    public int ElfMoveSongPlacedReachAutumn { get; set; } = 12;

    public int ElfMoveSongPlacedReachWinter { get; set; } = 4;

    public bool EnableElfGrowthSong { get; set; } = true;

    public double ElfGrowthSongSaplingHours { get; set; } = 24.0;

    public double ElfGrowthSongCooldownDays { get; set; } = 1.0;

    public bool EnableElfFutileSongSign { get; set; } = true;

    public bool EnableElfSongPlaceGuard { get; set; } = true;

    public double ElfSongPlaceGuardSeconds { get; set; } = 0.5;

    public bool EnableElfLivingLogs { get; set; } = true;

    public bool EnableElfSongScaling { get; set; } = true;

    public int ElfSongScaleRefLogs { get; set; } = 60;

    public int ElfSongScaleCapLogs { get; set; } = 600;

    public double ElfSongReachBase { get; set; } = 1.5;

    public int ElfSongReachMax { get; set; } = 6;

    public double ElfSongLogsPerDayBase { get; set; } = 4.0;

    public int ElfSongLogsPerDayMax { get; set; } = 16;

    public double ElfSongScaleSpring { get; set; } = 1.5;

    public double ElfSongScaleSummer { get; set; } = 1.0;

    public double ElfSongScaleAutumn { get; set; } = 0.75;

    public double ElfSongScaleWinter { get; set; } = 0.5;

    public double ElfSongBudgetWindowHours { get; set; } = 24.0;

    public bool EnableElfSongVoice { get; set; } = true;

    public double ElfSongHearRange { get; set; } = 16.0;

    public double ElfSongVolume { get; set; } = 0.25;

    public int ElfSongSpringSemitones { get; set; } = 2;

    public int ElfSongSummerSemitones { get; set; }

    public int ElfSongAutumnSemitones { get; set; } = -2;

    public int ElfSongWinterSemitones { get; set; } = -4;

    public double ElfSongChoirRange { get; set; } = 8.0;

    public int ElfSongHarmonySemitones { get; set; } = 7;

    public double ElfSongChoirHoldFactor { get; set; } = 0.75;

    public bool ElfSongUsePlayerVoice { get; set; } = true;

    public double ElfSongNoteSeconds { get; set; } = 0.8;

    public bool EnableElfSongFlow { get; set; } = true;

    public bool EnableElfSeasonFeel { get; set; } = true;

    public bool EnableElfLeafRustle { get; set; } = true;

    public double ElfLeafRustleSeconds { get; set; } = 0.6;

    public bool EnableElfTreeSilentSteps { get; set; } = true;

    public bool EnableElfPatience { get; set; } = true;

    public double ElfPatienceSeconds { get; set; } = 120.0;

    public double ElfPatienceMaxRadius { get; set; } = 128.0;

    public int ElfPatienceMaxGlimpses { get; set; } = 12;

    public double ElfPatienceObservationSeconds { get; set; } = 1.0;

    public double ElfPatienceGlimpseLifeMult { get; set; } = 2.0;

    public int WatchfulnessGlimpseCap { get; set; } = 2;

    public double ElfGlimpseBaseLife { get; set; } = 2.5;

    public bool EnableElfMoon { get; set; } = true;

    public double ElfMoonFullBrightness { get; set; } = 1.6;

    public double ElfMoonFullGlimpseLife { get; set; } = 1.5;

    public bool EnableElfForesight { get; set; } = true;

    public double ElfForesightRainHours { get; set; } = 12.0;

    public double ElfForesightStormDays { get; set; } = 2.0;

    public bool EnableElfAmbientWisps { get; set; } = true;

    public bool EnableElfWispRedesign { get; set; } = true;

    public bool ElfWispChimes { get; set; } = true;

    public double ElfAmbientWispIntervalMin { get; set; } = 3.0;

    public double ElfAmbientWispIntervalMax { get; set; } = 6.0;

    public int ElfAmbientWispMax { get; set; } = 4;

    public double ElfAmbientWispMinRange { get; set; } = 6.0;

    public double ElfAmbientWispMaxRange { get; set; } = 24.0;

    public bool EnableElfPatienceSign { get; set; } = true;

    public double ElfPatienceSignMaxAlpha { get; set; } = 0.35;

    public double ElfPatienceSignFadeSeconds { get; set; } = 1.0;

    public double ElfPatienceExhaleVolume { get; set; } = 0.3;

    public bool EnableElfPatienceWhileMoving { get; set; } = true;

    public double ElfPatienceSittingSeconds { get; set; } = 30.0;

    public bool ElfWatchDebugCommands { get; set; }

    public int ElfWispBaseCount { get; set; } = 3;

    public double ElfWispSeasonCountSpring { get; set; } = 3.0;

    public double ElfWispSeasonCountSummer { get; set; } = 2.1;

    public double ElfWispSeasonCountAutumn { get; set; } = 1.2;

    public double ElfWispSeasonCountWinter { get; set; } = 0.25;

    public double ElfWispPatienceCountMax { get; set; } = 2.0;

    public double ElfWispMoonCountMax { get; set; } = 1.5;

    public double ElfWispDayCountFactor { get; set; } = 0.35;

    public int ElfWispMaxCountSpring { get; set; } = 24;

    public int ElfWispMaxCountSummer { get; set; } = 20;

    public int ElfWispMaxCountAutumn { get; set; } = 16;

    public int ElfWispMaxCountWinter { get; set; } = 13;

    public int ElfWispLightCountSpring { get; set; } = 8;

    public int ElfWispLightCountSummer { get; set; } = 6;

    public int ElfWispLightCountAutumn { get; set; } = 5;

    public int ElfWispLightCountWinter { get; set; } = 3;

    public double ElfWispLightChanceSpring { get; set; } = 1.0;

    public double ElfWispLightChanceSummer { get; set; } = 0.65;

    public double ElfWispLightChanceAutumn { get; set; } = 0.35;

    public double ElfWispLightChanceWinter { get; set; }

    public double ElfWispLightRadiusMinSpring { get; set; } = 4.0;

    public double ElfWispLightRadiusMaxSpring { get; set; } = 6.0;

    public double ElfWispLightRadiusMinSummer { get; set; } = 3.0;

    public double ElfWispLightRadiusMaxSummer { get; set; } = 4.0;

    public double ElfWispLightRadiusMinAutumn { get; set; } = 1.5;

    public double ElfWispLightRadiusMaxAutumn { get; set; } = 2.5;

    public double ElfWispLightRadiusMinWinter { get; set; }

    public double ElfWispLightRadiusMaxWinter { get; set; }

    public double ElfWispFollowLag { get; set; } = 0.15;

    public bool ElfWispRainForesight { get; set; } = true;

    public double ElfWispRainForesightHours { get; set; } = 24.0;

    public double ElfWispSeekerRange { get; set; } = 32.0;

    public int ElfWispSeekerMax { get; set; } = 4;

    public double ElfWispLanternChanceSpring { get; set; } = 1.0;

    public double ElfWispLanternChanceSummer { get; set; } = 0.6;

    public double ElfWispLanternChanceAutumn { get; set; } = 0.3;

    public double ElfWispLanternChanceWinter { get; set; } = 0.1;

    public double ElfWispLanternLightRadiusSpring { get; set; } = 5.0;

    public double ElfWispLanternLightRadiusSummer { get; set; } = 4.5;

    public double ElfWispLanternLightRadiusAutumn { get; set; } = 3.5;

    public double ElfWispLanternLightRadiusWinter { get; set; } = 3.0;

    // â”€â”€ Dwarf ore-song (v1 wire-up) â”€â”€

    /// <summary>Master toggle for the Dwarf ore-song mechanic (the shared "rfraceability" hotkey,
    /// as a dwarf, makes nearby ore/gem deposits answer with a positioned sound per material).
    /// Server-authoritative seated stone listening.</summary>
    public bool DwarfOreSongEnabled { get; set; } = true;

    /// <summary>Different mineral voices per knock, clamped 1..3. Further knocks rotate
    /// through up to twelve detected minerals.</summary>
    public int OreSongMaxClusters { get; set; } = 3;

    // New names deliberately avoid silently retaining the old 16-block/10-second config values.
    /// <summary>Server scan radius, capped at 96. Reads loaded terrain only; no chunk generation.</summary>
    public int OreSongListeningRadius { get; set; } = 96;
    /// <summary>Minimum stillness before the knock. Budgeted cold searches may take longer.</summary>
    public int OreSongSettleMs { get; set; } = 2000;
    /// <summary>Recovery after finishing or cancelling, milliseconds.</summary>
    public int OreSongRestMs { get; set; } = 3000;
    /// <summary>ONE shared server work budget per 50ms tick, milliseconds. Clamped 0.25..2.
    /// A single engine unpack/lock cannot be preempted; /rforesong reports measured worst slices.</summary>
    public double OreSongServerBudgetMs { get; set; } = 1;
    /// <summary>Bounded memory-only chunk summary cache, clamped 64..1024; 30-second expiry.</summary>
    public int OreSongCacheChunks { get; set; } = 512;
    /// <summary>Concurrent listeners admitted on the server, clamped 1..8. Budget is shared.</summary>
    public int OreSongMaxListeners { get; set; } = 4;
    /// <summary>Client-only audio gain, 0..2, applied under the game's sound-effects volume.</summary>
    public float OreSongVolume { get; set; } = 1;

    public float OreSongFadeOutSeconds { get; set; } = 1f;

    public bool OreSongModdedEquivalents { get; set; } = true;

    // â”€â”€ Chunk scar tracker (passive data collector, no gameplay consumer -- see
    // ChunkScarTracker.cs's header and notes/race-mechanics/chunk-scar-archived.md) â”€â”€

    /// <summary>Master toggle for ChunkScarBreakPatch's write path only -- false makes the
    /// Harmony postfix return immediately with no moddata written. Does not gate /rfscar's
    /// read subcommands; they always report whatever is already on disk.</summary>
    public bool ChunkScarTrackingEnabled { get; set; }

    public int ChunkScarRevision { get; set; }

    /// <summary>In-game hours per one point of linear scar decay, applied at read time, never
    /// ticked: decayedCount = max(0, storedCount - floor(elapsedHours / this)).</summary>
    public double ChunkScarDecayHoursPerPoint { get; set; } = 24.0;

    /// <summary>Code.Path prefixes (game domain only) counted as a log/trunk break. Vanilla has
    /// no block family distinct from "log" for tree trunks (log.json's own texture is literally
    /// named "treetrunk") -- one prefix by default, config-driven in case a mod adds a separate
    /// trunk block.</summary>
    public string[] ChunkScarLogBlockCodePrefixes { get; set; } = new[] { "log-" };

    /// <summary>Code.Path prefixes (game domain only) counted toward the separate leaf-break
    /// counter -- recorded but never merged into the scar count, to test whether leaf-break
    /// volume (an axe felling one tree pops dozens of leaf blocks) would pollute a log-break
    /// signal.</summary>
    public string[] ChunkScarLeafBlockCodePrefixes { get; set; } = new[] { "leaves-", "leavesbranchy-" };

    /// <summary>Neighbour sample radius, in map chunks, for /rfscar around and /rfscar bench.
    /// Radius 1 = the 3x3 grid centered on the calling player's map chunk.</summary>
    public int ChunkScarNeighborSampleRadius { get; set; } = 1;

    // â”€â”€ Orc Smell â”€â”€

    /// <summary>Master toggle for the Orc Smell mechanic. Client-side only, no server authority.</summary>
    public bool SmellEnabled { get; set; } = true;

    /// <summary>Nearest spawn distance; arrival/body exclusion is independent of this.</summary>
    public double SmellJetInnerRadius { get; set; } = 2.0;

    /// <summary>Camera exclusion radius; body bounds and particle extent can stop wisps earlier.</summary>
    public double SmellArrivalRadius { get; set; } = 0.65;

    /// <summary>Amplitude of gentle sideways/vertical drift, tapered near arrival.</summary>
    public double SmellSwayAmplitude { get; set; } = 0.15;

    /// <summary>Versioned visual tuning migration. Revision 2 adds walking/slow full focus and body-size contrast.</summary>
    public int SmellVisualRevision { get; set; } = 0;

    internal bool MigrateSmellVisuals()
    {
        if (SmellVisualRevision >= 2) return false;
        if (SmellVisualRevision < 1)
        {
            SmellDriftSpeed = 1.2;
            SmellParticleLifeSec = 3.0;
            SmellJetInnerRadius = 2.0;
            SmellFocusReleaseMs = 200;
            SmellPassiveEnabled = false;
        }
        SmellFocusEngageMs = 9000;
        SmellParticleFadeInStartMs = 4500;
        SmellParticleFadeInFullMs = 13500;
        SmellParticleSizeBase = -0.04;
        SmellParticleSizePerSize = 0.20;
        SmellParticleSizeMin = 0.045;
        SmellParticleSizeMax = 0.32;
        SmellParticleCountFactorBase = 0.2;
        SmellParticleCountFactorPerSize = 0.65;
        SmellColorUnknown = new[] { 190, 225, 130 };
        SmellVisualRevision = 2;
        return true;
    }

    /// <summary>Exponent on equivalent body dimension (cube root of width squared times height).</summary>
    public double SmellVisualSizeExponent { get; set; } = 1.5;

    /// <summary>Particle width = base + per-size * BodyScale, clamped below.</summary>
    public double SmellParticleSizeBase { get; set; } = -0.04;
    public double SmellParticleSizePerSize { get; set; } = 0.20;
    public double SmellParticleSizeMin { get; set; } = 0.045;
    public double SmellParticleSizeMax { get; set; } = 0.32;

    /// <summary>Particle count multiplier at zero shaped body size, same base+per-size convention as
    /// SmellParticleSizeBase -- applied on top of the distance-based falloff so small prey read
    /// sparser than large prey at every distance, not just up close. TUNING: not locked.</summary>
    public double SmellParticleCountFactorBase { get; set; } = 0.2;

    /// <summary>Additional particle count multiplier per unit of shaped body size. TUNING: not
    /// locked.</summary>
    public double SmellParticleCountFactorPerSize { get; set; } = 0.65;

    /// <summary>Inward drift speed in real blocks/sec, converging toward the eyes with near-arrival easing.</summary>
    public double SmellDriftSpeed { get; set; } = 1.2;

    /// <summary>Managed particle lifetime in real seconds, independent of calendar speed.</summary>
    public double SmellParticleLifeSec { get; set; } = 3.0;

    /// <summary>Legacy setting retained for config compatibility; holding the ability key is always required.</summary>
    public bool SmellPassiveEnabled { get; set; } = false;

    /// <summary>Milliseconds of stillness for fully closed eyes; walking is capped at SmellWalkingVisionWeight.</summary>
    public int SmellFocusEngageMs { get; set; } = 9000;

    /// <summary>Milliseconds for the focus fog weight to ramp back out on hotkey release.</summary>
    public int SmellFocusReleaseMs { get; set; } = 200;

    /// <summary>Fog density value applied at full focus weight.</summary>
    public double SmellFocusFogDensity { get; set; } = 0.25;

    /// <summary>Milliseconds of eligible stationary focus before smell particles start
    /// appearing. Keyed off concentration duration (legacy held clock), independent of the
    /// fog ramp -- the world darkens first, the smell sense kicks in after.</summary>
    public int SmellParticleFadeInStartMs { get; set; } = 4500;

    /// <summary>Milliseconds held at which smell particles reach full opacity.</summary>
    public int SmellParticleFadeInFullMs { get; set; } = 13500;

    /// <summary>Jet RGB for sources classified Predator (CreatureDiet includes Protein, no plant categories).</summary>
    public int[] SmellColorPredator { get; set; } = new[] { 229, 57, 53 };

    /// <summary>Jet RGB for sources classified Herbivore (CreatureDiet has Fruit/Vegetable/Grain, no Protein).</summary>
    public int[] SmellColorHerbivore { get; set; } = new[] { 102, 187, 106 };

    /// <summary>Jet RGB for sources classified Omnivore (CreatureDiet has both Protein and a plant category).</summary>
    public int[] SmellColorOmnivore { get; set; } = new[] { 255, 179, 0 };

    /// <summary>Jet RGB fallback when diet doesn't cleanly classify. Matches the mechanic's original single color.</summary>
    public int[] SmellColorUnknown { get; set; } = new[] { 190, 225, 130 };

    /// <summary>Master toggle for tag-based predator detection. False falls back to
    /// diet-only classification (the pre-existing behavior) if tags misbehave in-game.</summary>
    public bool SmellUseEntityTags { get; set; } = true;

    /// <summary>Entity tags that mark a creature Predator regardless of diet (ANY match --
    /// modders apply predator/ferocious by feel, not a fixed schema, so real creatures have
    /// one without the other). New fauna mods may need new entries here without a rebuild.</summary>
    public string[] SmellPredatorTags { get; set; } = new[] { "predator", "ferocious" };

    /// <summary>Entity codes (domain:path) forced to Predator regardless of tags or diet --
    /// escape hatch for dangerous creatures that are untagged and whose diet reads as
    /// harmless (e.g. an aggressive omnivore boss mob that would otherwise classify
    /// identically to a farm animal).</summary>
    public string[] SmellForcePredatorCodes { get; set; } = new[] { "feverstonewilds:hellboar" };

    public bool EnableRend { get; set; } = true;

    public double RendFreshMinutes { get; set; } = 5.0;

    public double RendHoldSeconds { get; set; } = 1.5;

    public int RendRepeatSlackMs { get; set; } = 250;

    public int RendHoldSlackMs { get; set; } = 250;

    public double RendReach { get; set; } = 3.0;

    public bool EnableOrcRendChew { get; set; } = true;

    public string OrcRendChewSound { get; set; } = "game:sounds/player/eat_crunchy";

    public double OrcRendChewPitch { get; set; } = 0.8;

    public double OrcRendChewVolume { get; set; } = 1.0;

    public double OrcRendChewRange { get; set; } = 16.0;

    public double OrcRendChewFadeSeconds { get; set; } = 0.3;

    public double RendLeanMaxVolume { get; set; } = 0.35;

    public double RendStandardMaxVolume { get; set; } = 2.1;

    public double RendSaturationFactor { get; set; } = 1.0;

    public double RendMaxSaturation { get; set; } = 1500.0;

    public double RendMeatKeptFraction { get; set; }

    public bool EnableRendBloodBurst { get; set; } = true;

    public double RendBloodScaleMin { get; set; } = 0.1;

    public double RendBloodScaleMax { get; set; } = 2.0;

    public int RendBloodParticlesBase { get; set; } = 150;

    public int RendBloodParticlesMax { get; set; } = 300;

    public int[] RendBloodColorRgb { get; set; } = new int[3] { 150, 8, 8 };

    public double RendBloodParticleSeconds { get; set; } = 4.0;

    public bool EnableRendSplatterSound { get; set; } = true;

    public double RendSplatterSoundMinScale { get; set; } = 0.4;

    public bool EnableRendBloodDecals { get; set; } = true;

    public int RendBloodDecalRaysBase { get; set; } = 300;

    public int RendBloodDecalRaysMax { get; set; } = 600;

    public double RendBloodDecalMinScale { get; set; } = 0.3;

    public double RendBloodDecalRangeBase { get; set; } = 1.0;

    public double RendBloodDecalRangePerScale { get; set; } = 1.0;

    public double RendBloodDecalRangeMax { get; set; } = 3.0;

    public int RendBloodDecalMaxPerFace { get; set; } = 24;

    public double RendBloodDecalCleanupMinutes { get; set; } = 30.0;

    public double RendBloodDecalDays { get; set; } = 20.0;

    public double RendBloodDecalRedShare { get; set; } = 0.67;

    public double RendBloodedMinutes { get; set; } = 10.0;

    public double RendBloodedScaleMin { get; set; } = 0.5;

    public double RendBloodedScaleMax { get; set; } = 1.5;

    public bool EnableOrcSharedCarcass { get; set; } = true;

    public double OrcSharedCarcassSeconds { get; set; } = 20.0;

    public double OrcSharedCarcassOtherShare { get; set; } = 0.5;

    public double OrcSharedCarcassNearRange { get; set; } = 24.0;

    public double OrcKillScentRange { get; set; } = 64.0;

    public bool EnableOrcSharedCarcassLootGuard { get; set; } = true;

    public bool EnableOrcRendBySize { get; set; } = true;

    public double RendSatietyPerVolume { get; set; } = 1000.0;

    public double HazeBloodedDensity { get; set; }

    public int[] HazeBloodDripColorRgb { get; set; } = new int[3] { 140, 10, 10 };

    public double HazeBloodDripLifeSeconds { get; set; } = 0.8;

    public double HazeBloodDripDensity { get; set; } = 1.5;

    public bool EnableRaceStartLevels { get; set; } = true;

    public RaceStartLevelRow[] RaceStartLevels { get; set; } = new RaceStartLevelRow[9]
    {
        new RaceStartLevelRow
        {
            Race = "Dwarf",
            Domain = "MET",
            Level = 5
        },
        new RaceStartLevelRow
        {
            Race = "Dwarf",
            Domain = "MIN",
            Level = 5
        },
        new RaceStartLevelRow
        {
            Race = "Elf",
            Domain = "FOR",
            Level = 5
        },
        new RaceStartLevelRow
        {
            Race = "Elf",
            Domain = "RAN",
            Level = 5
        },
        new RaceStartLevelRow
        {
            Race = "Elf",
            Domain = "ARC",
            Level = 1
        },
        new RaceStartLevelRow
        {
            Race = "Orc",
            Domain = "HUN",
            Level = 5
        },
        new RaceStartLevelRow
        {
            Race = "Orc",
            Domain = "MEL",
            Level = 5
        },
        new RaceStartLevelRow
        {
            Race = "Goblin",
            Domain = "FOR",
            Level = 5
        },
        new RaceStartLevelRow
        {
            Race = "Goblin",
            Domain = "PAN",
            Level = 5
        }
    };

    public bool EnableRaceLevelResetCommand { get; set; } = true;

    public bool EnableDwarfForgeHands { get; set; } = true;

    public double DwarfBareHandMaxTemp { get; set; } = 700.0;

    public bool EnableDwarfSunThirst { get; set; } = true;

    public double DwarfSunThirstFactor { get; set; } = 1.5;

    public bool EnableDwarfCreak { get; set; } = true;

    public double DwarfCreakCheckSeconds { get; set; } = 2.0;

    public int DwarfCreakScanHeight { get; set; } = 4;

    public int DwarfCreakScanRadius { get; set; } = 1;

    public double DwarfCreakCacheSeconds { get; set; } = 10.0;

    public double DwarfCreakMinInstability { get; set; } = 0.5;

    public double DwarfCreakStillSeconds { get; set; } = 2.0;

    public double DwarfCreakPitch { get; set; } = 0.85;

    public double DwarfCreakMaxVolume { get; set; } = 0.9;

    public int DwarfCreakFadeMs { get; set; } = 300;

    public bool DwarfCreakLogCost { get; set; }

    public bool EnableDwarfStoneSense { get; set; } = true;

    public double DwarfStoneSenseLingerSeconds { get; set; } = 8.0;

    public double DwarfStoneSenseRefreshSeconds { get; set; } = 2.0;

    public bool EnableOreSongWorldAnchor { get; set; } = true;

    public double[] OreSongBandDistances { get; set; } = new double[4] { 3.0, 6.0, 12.0, 20.0 };

    public double OreSongReferenceDistance { get; set; } = 3.01;

    public bool EnableOreSongDepthRange { get; set; } = true;

    public double OreSongRadiusMid { get; set; } = 64.0;

    public double OreSongDepthMid { get; set; } = 64.0;

    public double OreSongRadiusDeep { get; set; } = 96.0;

    public double OreSongDepthDeep { get; set; } = 128.0;

    public bool EnableOreSongChoir { get; set; } = true;

    public double OreSongChoirRange { get; set; } = 32.0;

    public int OreSongChoirVoices { get; set; } = 5;

    public bool EnableDwarfHeavyFeet { get; set; } = true;

    public double DwarfStepPitch { get; set; } = 0.8;

    public bool EnableDwarfPlantedFeet { get; set; } = true;

    public double DwarfPlantedFeetCooldownSeconds { get; set; } = 1.0;

    public string DwarfPlantedFeetSound { get; set; } = "game:sounds/thud";

    public double DwarfPlantedFeetRange { get; set; } = 16.0;

    public double DwarfPlantedFeetVolume { get; set; } = 0.8;

    public bool EnableDwarfCalmStone { get; set; } = true;

    public double DwarfCalmStoneSeconds { get; set; } = 2.0;

    public int DwarfCalmStoneHammerDamage { get; set; } = 1;

    public string[] DwarfCalmStoneAllowPrefixes { get; set; } = new string[2] { "game:rock-", "game:crackedrock-" };

    public string DwarfCalmStoneSound { get; set; } = "game:sounds/block/rock-hit-pickaxe";

    public double DwarfCalmStoneRange { get; set; } = 16.0;

    public bool EnableRaceChangeRefresh { get; set; } = true;

    public bool EnableDwarfTrail { get; set; } = true;

    public double DwarfTrailSpacing { get; set; } = 4.0;

    public double DwarfTrailLoopRadius { get; set; } = 3.0;

    public int DwarfTrailMaxPoints { get; set; } = 512;

    public int DwarfTrailShowPoints { get; set; } = 6;

    public double DwarfTrailJoinDiscardDistance { get; set; } = 16.0;

    public double DwarfTrailSaveSeconds { get; set; } = 60.0;

    public int DwarfTrailFogColor { get; set; } = -992064;

    public int DwarfTrailFogCount { get; set; } = 2;

    public double DwarfTrailFogSize { get; set; } = 0.35;

    public int DwarfTrailFogGlow { get; set; } = 60;

    public int OreSongRotationResetBlocks { get; set; } = 4;

    public Dictionary<string, double> OreSongMaterialWeights { get; set; } = new Dictionary<string, double> { ["quartz"] = 0.0 };

    public double OreSongBandPenalty { get; set; } = 0.25;

    public Dictionary<string, int> OreSongMaterialSemitones { get; set; } = new Dictionary<string, int>
    {
        ["coal"] = -7,
        ["galena"] = -7,
        ["iron"] = -5,
        ["chromite"] = -5,
        ["ilmenite"] = -2,
        ["nativecopper"] = 0,
        ["cassiterite"] = 0,
        ["sphalerite"] = 3,
        ["bismuthinite"] = 3,
        ["olivine"] = 5,
        ["quartz"] = 5,
        ["emerald"] = 7,
        ["diamond"] = 7,
        ["nativesilver"] = 10,
        ["nativegold"] = 12,
        ["unknown"] = 0
    };

    public int OreSongVoiceSpacingMs { get; set; } = 3500;

    public int OreSongVoiceFadeMs { get; set; } = 500;

    public int OreSongListenMaxMs { get; set; } = 30000;

    public int OreSongBedSemitones { get; set; }

    public double OreSongBedVolume { get; set; } = 0.16;

    public int OreSongEndOpenSemitones { get; set; } = 7;

    public int OreSongEndClosedSemitones { get; set; } = -12;

    public double OreSongGatherSeconds { get; set; } = 6.0;

    public bool EnableOreSongChoirHarmony { get; set; } = true;

    public int OreSongChoirMaxPartners { get; set; } = 3;

    public double OreSongChoirPartnerVolume { get; set; } = 0.5;

    public int OreSongChoirHarmonySemitones { get; set; } = 7;

    public bool EnableOreSongTestCommand { get; set; }

    public bool EnableOrcSoundTestCommand { get; set; }

    public string OrcRoarVersion { get; set; } = "A";

    public bool EnableDwarfForgeHeat { get; set; } = true;

    public double DwarfForgeHeatFactor { get; set; } = 0.5;

    public string[] DwarfForgeHeatSources { get; set; } = new string[5] { "BlockEntityForge", "BlockEntityBloomery", "BlockEntityPitKiln", "BlockEntityCoalPile", "BlockLava" };

    internal RFMechanicsConfig Clone()
    {
        return (RFMechanicsConfig)MemberwiseClone();
    }
}

public class HalfGiantAnimalCarrySizeOverride
{
    public double MaximumVolume { get; set; }
    public double MaximumDimension { get; set; }
}

/// <summary>Reusable per-band triple (Lean/Standard/Bulky), used for every Phase 3 band stat
/// that varies across all three bands.</summary>
public class OrcBandTriple
{
    public double Lean { get; set; }
    public double Standard { get; set; }
    public double Bulky { get; set; }
}

/// <summary>Hysteresis threshold pair -- Lean/Standard boundary and Standard/Bulky boundary.
/// Used for both BandUpThresholds and BandDownThresholds.</summary>
public class OrcBandUpDown
{
    public double LeanToStandard { get; set; }
    public double StandardToBulky { get; set; }
}
