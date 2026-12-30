using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using System.Diagnostics;
using System.Linq;

namespace rfmechanics;

internal sealed partial class WatchfulnessRenderer : IRenderer
{
    private const int CandidateCap = 64, QueryBudget = 256, CueCap = 8;

    private const int StatFrames = 120;

    private const int TailSegments = 3;

    private const int QuadCap = 320;

    private static int nextCueSerial;

    private readonly ElfWispVisuals visuals;

    private ElfWispValues look;

    private readonly double[] frameMs = new double[120];

    private readonly double[] wispMs = new double[120];

    private int statAt;

    private int statCount;
    private sealed class Sample
    {
        internal Entity Entity = null!;
        internal readonly Vec3d Position = new();
        internal double Time, NextCue;
        internal int Generation;
        internal bool WasOnScreen;
        internal bool AwarenessEligible;
        internal double Observation;
    }
    private sealed class Cue
    {
        internal Sample? Source;
        internal readonly Vec3d Position = new();
        internal double Born;

        internal readonly int Serial = nextCueSerial++;
        internal bool Traced, Submitted, PeakLogged;

        internal bool Flown;

        internal double Veil = 1.0;

        internal double VeilAt;

        internal bool Veiled;
    }

    private struct CoreDraw
    {
        internal double X;

        internal double Y;

        internal double Z;

        internal double Size;

        internal double Spin;

        internal double Alpha;
    }

    private const int SeekCandidateCap = 32;

    private const double HeadingSmoothing = 4.0;

    private readonly List<Entity> seekCandidates = new List<Entity>(32);

    private readonly Dictionary<long, double> seekCooldown = new Dictionary<long, double>();

    private readonly List<long> cooldownScratch = new List<long>();

    private readonly HashSet<long> seeking = new HashSet<long>();

    private readonly Dictionary<AssetLocation, bool> eligibleByCode = new Dictionary<AssetLocation, bool>();

    private readonly ElfWispLanternClock lanternClock = new ElfWispLanternClock();

    private readonly Vec3d seekAt = new Vec3d();

    private readonly Vec3d lanternLight = new Vec3d();

    private ActionConsumable<Entity>? seekVisitor;

    private RFMechanicsConfig? seekCfg;

    private AmbientWisp? lantern;

    private double seekScanAt;

    private double calmShow = 1.0;

    private double lanternLevel;

    private double lanternRadius;

    private double lanternHeading;

    private double lanternHx;

    private double lanternHz;

    private double prevBodyX;

    private double prevBodyZ;

    private double bodySpeed;

    private int seekVisits;

    private int seekerCount;

    private bool calmHidden;

    private bool havePrevBody;

    private bool lightPlaced;

    private readonly AmbientWisp?[] joiners = new AmbientWisp[3];

    private int joinerCount;

    private int harmonyCount;

    private int dittyCount;

    private int dittyIndex;

    private int dittySeed;

    private int dittyWalk;

    private double joinCheckAt;

    private double harmonyAt;

    private double dittyAt;

    private double dittyStart;

    private double dittyVolume;

    private double joinSiteX;

    private double joinSiteY;

    private double joinSiteZ;

    private double joinSongStart = -1.0;

    private ElfSongVoiceModSystem? songVoice;

    private const int TreeSearchRadius = 10;

    private const int TreeSearchStep = 2;

    private const int GroundSearchUp = 4;

    private const int GroundSearchDepth = 20;

    private const int SpawnAttempts = 3;

    private const double AmbientCheckSeconds = 0.1;

    private static int nextAmbientSerial;

    private readonly List<AmbientWisp> ambient = new List<AmbientWisp>(12);

    private readonly Vec3d ambientAt = new Vec3d();

    private readonly Vec3d flyAt = new Vec3d();

    private readonly HashSet<long> spotted = new HashSet<long>();

    private readonly Dictionary<long, double> quietUntil = new Dictionary<long, double>();

    private readonly ElfWispAnchors anchors = new ElfWispAnchors();

    private double ambientSpawnAt;

    private double ambientCheckAt;

    private double patienceRamp;

    private double moonFullness;

    private double ambientLast;

    private double stillSince;

    private int ambientTarget;

    private const double VelocitySmoothing = 8.0;

    private const double AnchorStandOff = 0.75;
    private readonly ICoreClientAPI api;
    private readonly ElfWatchfulnessModSystem stance;
    private readonly EntityPartitioning partitions;

    private readonly CardinalSenseModSystem sense;

    private readonly ElfWatchSyncModSystem sync;
    private readonly Dictionary<long, Sample> samples = new(CandidateCap);
    private readonly List<long> remove = new(CandidateCap);
    private readonly List<Cue> cues = new(CueCap);
    private readonly MeshData mesh = new MeshData(1280, 1920, withNormals: false, withUv: true, withRgba: true, withFlags: false);
    private readonly Vec3d origin = new(), camera = new(), body = new(), lastBody = new(), point = new();
    private readonly BlockPos blockPos = new(0);
    private readonly Vintagestory.API.Common.ActionConsumable<Entity> visitor;
    private MeshRef? meshRef;
    private IShaderProgram? shader;
    private bool failed, haveBody;
    private bool testRequested;
    private int dimension, generation, visited, cursor, checks, emitted;
    private double now, sampleAt, refreshAt, logAt, radius;

    private double moonBrightness = 1.0;

    private readonly WatchfulnessPatienceClock patience = new WatchfulnessPatienceClock();

    private readonly WatchfulnessPatienceSign sign;

    private readonly double[] rainSamples = new double[25];

    private readonly Vec3d foresightFrom = new Vec3d();

    private WeatherSystemBase? weather;

    private SystemTemporalStability? stability;

    private bool foresightFailed;

    private double foresightAt = double.NaN;

    private double rainAtHours = double.NaN;

    private double rainShare;

    private double stormAmount;

    private double foretellStrength;

    private readonly ElfWispRainForesight foretell;

    private readonly ElfWispChimes chimes;
    private double traceUntil;
    private int traceBudget;
    private bool previewRequested;
    private readonly float[] projection = new float[16];
    private EntityPlayer? self;

    private readonly ElfWispCore core;

    private readonly ElfWispSparkles sparkles;

    private readonly ElfWispLook wispLook = new ElfWispLook();

    private readonly CoreDraw[] coreDraws = new CoreDraw[64];

    private int coreCount;

    private bool redesignFrame;

    private bool underLeaves;

    private bool wasActive;

    private bool leaving;

    private double canopyAt = double.NegativeInfinity;

    private double canopySampled = double.NegativeInfinity;

    private double canopyBlendAt = double.NegativeInfinity;

    private double canopyPending;

    private double canopyBlend;

    private double sparkleChance;

    private double lightDay = 1.0;

    private readonly ElfWispLights lights;

    private const float ShineFallbackBoost = 1.6f;

    private const string LightsUnavailable = "Elf wisp lights unavailable; shining wisps brighten their halo instead. Check the client log.";
    public double RenderOrder => 0.07;
    public int RenderRange => 64;

    private void ClearJobs()
    {
        lantern = null;
        lanternClock.Reset();
        lanternLevel = (lanternHx = (lanternHz = (bodySpeed = 0.0)));
        lightPlaced = (havePrevBody = false);
        seekCandidates.Clear();
        seekCooldown.Clear();
        seeking.Clear();
        eligibleByCode.Clear();
        seekScanAt = 0.0;
        seekerCount = 0;
    }

    private void UpdateCalm(RFMechanicsConfig cfg, double dt)
    {
        bool hasBreakEntry = self.Stats["animalSeekingRange"]?.ValuesByKey.ContainsKey("rfmechanics-elfcalm-break") ?? false;
        PlayerRaceBehavior? behavior = self.GetBehavior<PlayerRaceBehavior>();
        bool isElf = behavior != null && behavior.Race == PlayerRace.Elf;
        calmHidden = ElfWispJobRules.Hides(leaving, ElfWispJobRules.HidesWisps(cfg.EnableElfCalm, isElf, hasBreakEntry));
        calmShow = ElfWispJobRules.CalmShowStep(calmShow, calmHidden, dt, look.Jobs.CalmFade);
    }

    private void UpdateJobs(RFMechanicsConfig cfg, double dt)
    {
        ElfWispJobSettings jobs = look.Jobs;
        if (havePrevBody && dt > 0.0)
        {
            double num = (body.X - prevBodyX) / dt;
            double num2 = (body.Z - prevBodyZ) / dt;
            double num3 = Math.Sqrt(num * num + num2 * num2);
            bodySpeed += (num3 - bodySpeed) * Math.Min(1.0, dt * 8.0);
            if (num3 >= jobs.WalkSpeed)
            {
                double num4 = num / num3;
                double num5 = num2 / num3;
                double num6 = ((lanternHx == 0.0 && lanternHz == 0.0) ? 1.0 : Math.Min(1.0, dt * 4.0));
                lanternHx += (num4 - lanternHx) * num6;
                lanternHz += (num5 - lanternHz) * num6;
                lanternHeading = ElfWispJobRules.HeadingYaw(lanternHx, lanternHz, lanternHeading);
            }
        }
        prevBodyX = body.X;
        prevBodyZ = body.Z;
        havePrevBody = true;
        ScanSeekers(cfg);
        ElfWispLanternEvent elfWispLanternEvent = lanternClock.Step(bodySpeed, self.OnGround, dt, jobs);
        if (elfWispLanternEvent == ElfWispLanternEvent.Roll && !calmHidden)
        {
            TryLantern(cfg);
        }
        else if (elfWispLanternEvent == ElfWispLanternEvent.Release)
        {
            ReleaseLantern();
        }
        else if (lantern != null && !ElfWispJobRules.LanternAllowed(patienceRamp))
        {
            ReleaseLantern();
            lanternClock.Active = false;
        }
        lanternLevel = ElfWispJobRules.LightLevelStep(lanternLevel, lanternClock.Active, dt, jobs.LightFade);
        AmbientWisp ambientWisp = lantern;
        if (lanternLevel <= 0.0 && ambientWisp == null)
        {
            lightPlaced = false;
        }
        if (ambientWisp != null && ambientWisp.Fading)
        {
            ambientWisp = (lantern = null);
            lanternClock.Active = false;
        }
        if (ambientWisp != null)
        {
            LanternTarget(ambientWisp, out var x, out var y, out var z);
            if (!lightPlaced)
            {
                lanternLight.Set(x, y, z);
                lightPlaced = true;
            }
            else
            {
                lanternLight.Set(ElfWispAwarenessRules.Follow(lanternLight.X, x, dt, jobs.LanternLag), ElfWispAwarenessRules.Follow(lanternLight.Y, y, dt, jobs.LanternLag), ElfWispAwarenessRules.Follow(lanternLight.Z, z, dt, jobs.LanternLag));
            }
        }
    }

    private void ScanSeekers(RFMechanicsConfig cfg)
    {
        if (now < seekScanAt)
        {
            return;
        }
        seekScanAt = now + Math.Max(0.2, look.Jobs.ScanSeconds);
        seekCandidates.Clear();
        cooldownScratch.Clear();
        foreach (KeyValuePair<long, double> item in seekCooldown)
        {
            if (item.Value <= now)
            {
                cooldownScratch.Add(item.Key);
            }
        }
        foreach (long item2 in cooldownScratch)
        {
            seekCooldown.Remove(item2);
        }
        if (!calmHidden && cfg.ElfWispSeekerMax > 0 && !ColumnUnderground(body.X, body.Y, body.Z))
        {
            seekCfg = cfg;
            seekVisits = 0;
            if (seekVisitor == null)
            {
                seekVisitor = VisitSeek;
            }
            partitions.WalkEntities(body.X, body.Y, body.Z, cfg.ElfWispSeekerRange, seekVisitor, null, EnumEntitySearchType.Creatures);
        }
    }

    private bool ColumnUnderground(double x, double y, double z)
    {
        return ElfWispJobRules.Underground(y, api.World.BlockAccessor.GetRainMapHeightAt((int)Math.Floor(x), (int)Math.Floor(z)), look.Jobs.Underground);
    }

    private bool VisitSeek(Entity e)
    {
        seekVisits++;
        RFMechanicsConfig rFMechanicsConfig = seekCfg;
        if (e is EntityAgent && !(e is EntityPlayer) && Valid(e))
        {
            Position(e, seekAt);
            double num = seekAt.X - body.X;
            double num2 = seekAt.Y - body.Y;
            double num3 = seekAt.Z - body.Z;
            double elfWispSeekerRange = rFMechanicsConfig.ElfWispSeekerRange;
            if (num * num + num2 * num2 + num3 * num3 <= elfWispSeekerRange * elfWispSeekerRange && EligibleCreature(e, rFMechanicsConfig) && !ColumnUnderground(seekAt.X, seekAt.Y, seekAt.Z) && seekCandidates.Count < 32)
            {
                seekCandidates.Add(e);
            }
        }
        return seekVisits < 256;
    }

    private bool EligibleCreature(Entity e, RFMechanicsConfig cfg)
    {
        AssetLocation code = e.Code;
        if (code == null)
        {
            return false;
        }
        if (eligibleByCode.TryGetValue(code, out var value))
        {
            return value;
        }
        string[] tags = e.Api.EntityTagRegistry.SlowEnumerateTagNames(e.Tags).ToArray();
        bool flag = ElfWispJobRules.EligibleCode(code.ToString(), isPlayer: false, tags, cfg.ElfCalmIgnoredBy);
        eligibleByCode[code] = flag;
        return flag;
    }

    private Entity? NextSeekTarget()
    {
        Entity result = null;
        double num = double.MaxValue;
        foreach (Entity seekCandidate in seekCandidates)
        {
            if (!seeking.Contains(seekCandidate.EntityId) && !seekCooldown.ContainsKey(seekCandidate.EntityId) && Valid(seekCandidate))
            {
                Position(seekCandidate, seekAt);
                double num2 = seekAt.X - body.X;
                double num3 = seekAt.Y - body.Y;
                double num4 = seekAt.Z - body.Z;
                double num5 = num2 * num2 + num3 * num3 + num4 * num4;
                if (num5 < num)
                {
                    result = seekCandidate;
                    num = num5;
                }
            }
        }
        return result;
    }

    private bool SpawnJobWisp(RFMechanicsConfig cfg, float[] view, ElfSeason season, Entity? prey)
    {
        ElfWispJob elfWispJob = ElfWispJobRules.PickJob(prey != null, seekerCount, cfg.ElfWispSeekerMax, ambientTarget, api.World.Rand.NextDouble(), look.Jobs.WandererShare);
        if (elfWispJob == ElfWispJob.Seeker && prey != null && SpawnSeeker(cfg, prey))
        {
            return true;
        }
        if (elfWispJob == ElfWispJob.Wanderer && SpawnWanderer(cfg))
        {
            return true;
        }
        if (anchors.Count <= 0)
        {
            return TrySpawn(cfg, view);
        }
        return SpawnNearAnchor(cfg, season);
    }

    private bool SpawnSeeker(RFMechanicsConfig cfg, Entity prey)
    {
        Random rand = api.World.Rand;
        ElfWispJobSettings jobs = look.Jobs;
        Position(prey, flyAt);
        for (int i = 0; i < 3; i++)
        {
            if (ambient.Count >= 64)
            {
                break;
            }
            ElfWispJobRules.SeekerOffset(rand.NextDouble() * 2.0 * Math.PI, jobs.RingMin, jobs.RingMax, rand.NextDouble(), out var dx, out var dz);
            double num = ElfWispJobRules.Between(jobs.HeightMin, jobs.HeightMax, rand.NextDouble());
            double num2 = flyAt.X + dx;
            double num3 = flyAt.Y + num;
            double num4 = flyAt.Z + dz;
            if (Occupied((int)Math.Floor(num2), (int)Math.Floor(num3), (int)Math.Floor(num4)) == 0 && ClearRay(num2, num3, num4))
            {
                AmbientWisp ambientWisp = NewAmbient(cfg, num2, num3, num4);
                ambientWisp.Job = ElfWispJob.Seeker;
                ambientWisp.SeekEntity = prey;
                ambientWisp.SeekId = prey.EntityId;
                ambientWisp.OffsetY = ElfWispJobRules.FigureHeight(jobs.FigureHeight);
                ambientWisp.Life = double.PositiveInfinity;
                ambientWisp.Held = 0.0;
                ambientWisp.Follow.Set(flyAt.X, flyAt.Y, flyAt.Z);
                ambient.Add(ambientWisp);
                seeking.Add(prey.EntityId);
                return true;
            }
        }
        seekCooldown[prey.EntityId] = now + jobs.Cooldown;
        return false;
    }

    private bool SpawnWanderer(RFMechanicsConfig cfg)
    {
        Random rand = api.World.Rand;
        ElfWispJobSettings jobs = look.Jobs;
        for (int i = 0; i < 3; i++)
        {
            if (ambient.Count >= 64)
            {
                break;
            }
            double num = rand.NextDouble() * 2.0 * Math.PI;
            double num2 = ElfWispJobRules.Between(jobs.WandererMin, jobs.WandererMax, rand.NextDouble());
            double num3 = body.X + Math.Sin(num) * num2;
            double num4 = body.Z + Math.Cos(num) * num2;
            if (OpenAirAbove(num3, num4, WatchfulnessAmbientRules.Height(rand.NextDouble(), look.AmbientHeightMin, look.AmbientHeightSpan), out var y) && api.World.BlockAccessor.GetRainMapHeightAt((int)Math.Floor(num3), (int)Math.Floor(num4)) < (int)Math.Floor(y) && ClearRay(num3, y, num4))
            {
                AmbientWisp ambientWisp = NewAmbient(cfg, num3, y, num4);
                if (!NearestTree(ambientWisp.Position, out var _, out var _))
                {
                    ambientWisp.Job = ElfWispJob.Wanderer;
                    ambientWisp.Speed = jobs.WandererSpeed;
                    ambient.Add(ambientWisp);
                    return true;
                }
            }
        }
        return false;
    }

    private void ReleaseSeeker(AmbientWisp wisp, double fadeSeconds)
    {
        if (!wisp.Fading)
        {
            seekCooldown[wisp.SeekId] = now + look.Jobs.Cooldown;
            wisp.SeekEntity = null;
            FadeWisp(wisp, fadeSeconds);
        }
    }

    private bool SeekerKeeps(RFMechanicsConfig cfg, AmbientWisp wisp)
    {
        Entity seekEntity = wisp.SeekEntity;
        if (seekEntity == null || !Valid(seekEntity))
        {
            return false;
        }
        Position(seekEntity, seekAt);
        double num = seekAt.X - body.X;
        double num2 = seekAt.Y - body.Y;
        double num3 = seekAt.Z - body.Z;
        return ElfWispJobRules.SeekerKeeps(alive: true, Math.Sqrt(num * num + num2 * num2 + num3 * num3), cfg.ElfWispSeekerRange, ColumnUnderground(seekAt.X, seekAt.Y, seekAt.Z), ColumnUnderground(body.X, body.Y, body.Z));
    }

    private void MoveSeeker(RFMechanicsConfig cfg, AmbientWisp wisp, double dt)
    {
        ElfWispJobSettings jobs = look.Jobs;
        wisp.Held = ElfWispAwarenessRules.HoldAge(wisp.Held, dt, look.AmbientFadeIn, look.AmbientFadeOut);
        wisp.Calm = ElfWispAwarenessRules.Follow(wisp.Calm, 1.0, dt, cfg.ElfWispFollowLag);
        Entity seekEntity = wisp.SeekEntity;
        if (seekEntity == null || !Valid(seekEntity))
        {
            ReleaseSeeker(wisp, look.Awareness.Fade);
            return;
        }
        Position(seekEntity, flyAt);
        wisp.Follow.Set(ElfWispAwarenessRules.Follow(wisp.Follow.X, flyAt.X, dt, jobs.SeekerLag), ElfWispAwarenessRules.Follow(wisp.Follow.Y, flyAt.Y, dt, jobs.SeekerLag), ElfWispAwarenessRules.Follow(wisp.Follow.Z, flyAt.Z, dt, jobs.SeekerLag));
        double num = wisp.Follow.X - wisp.Position.X;
        double num2 = wisp.Follow.Y + wisp.OffsetY - wisp.Position.Y;
        double num3 = wisp.Follow.Z - wisp.Position.Z;
        double num4 = ElfWispAwarenessRules.StepShare(Math.Sqrt(num * num + num2 * num2 + num3 * num3), Math.Min(jobs.SeekerSpeed, 1.5), dt);
        wisp.Position.Add(num * num4, num2 * num4, num3 * num4);
    }

    private void TryLantern(RFMechanicsConfig cfg)
    {
        if (!ElfWispJobRules.LanternAllowed(patienceRamp))
        {
            return;
        }
        double seasonRel = WispYear(cfg);
        ElfWispSettings s = ElfWatchSyncModSystem.WispSettings(cfg);
        if (!ElfWispJobRules.LanternRoll(api.World.Rand.NextDouble(), ElfWispJobRules.LanternChance(seasonRel, s)))
        {
            return;
        }
        AmbientWisp ambientWisp = null;
        double num = double.MaxValue;
        foreach (AmbientWisp item in ambient)
        {
            if ((item.Job == ElfWispJob.Keeper || item.Job == ElfWispJob.Wanderer) && !item.Fading && !item.Anchor && !item.Summoned && !item.Joined && !(item.Called >= 0.0) && !(item.GapUntil > 0.0))
            {
                double num2 = item.At.SquareDistanceTo(body);
                if (num2 < num)
                {
                    ambientWisp = item;
                    num = num2;
                }
            }
        }
        if (ambientWisp != null)
        {
            ambientWisp.Job = ElfWispJob.Lantern;
            ambientWisp.Shines = false;
            ambientWisp.LightRadius = 0.0;
            NewLanternSpot(ambientWisp);
            lantern = ambientWisp;
            lanternRadius = ElfWispJobRules.LanternRadius(seasonRel, s);
            lanternClock.Active = true;
        }
    }

    private void ReleaseLantern()
    {
        AmbientWisp ambientWisp = lantern;
        lantern = null;
        if (ambientWisp != null)
        {
            FadeWisp(ambientWisp, look.Jobs.LightFade);
        }
    }

    private void NewLanternSpot(AmbientWisp wisp)
    {
        Random rand = api.World.Rand;
        ElfWispJobSettings jobs = look.Jobs;
        wisp.Side = ElfWispJobRules.LanternSide(rand.NextDouble(), rand.NextDouble() < 0.5);
        wisp.Ahead = ElfWispJobRules.Between(jobs.AheadMin, jobs.AheadMax, rand.NextDouble());
        wisp.OffsetY = ElfWispJobRules.Between(jobs.LanternHeightMin, jobs.LanternHeightMax, rand.NextDouble());
        wisp.Slide = 0.0;
    }

    private void LanternTarget(AmbientWisp wisp, out double x, out double y, out double z)
    {
        ElfWispJobRules.LanternOffset(lanternHeading, wisp.Side, wisp.Ahead, out var dx, out var dz);
        double num = Math.Atan2(dx, dz) + wisp.Slide;
        x = body.X + Math.Sin(num) * wisp.Ahead;
        y = body.Y + wisp.OffsetY;
        z = body.Z + Math.Cos(num) * wisp.Ahead;
    }

    private void SlideLantern(AmbientWisp wisp, double dt)
    {
        float[] cameraMatrixOriginf = api.Render.CameraMatrixOriginf;
        if (WatchfulnessAmbientRules.ViewYaw(0f - cameraMatrixOriginf[2], 0f - cameraMatrixOriginf[10], out var yaw))
        {
            ElfWispJobRules.LanternOffset(lanternHeading, wisp.Side, wisp.Ahead, out var dx, out var dz);
            double num = Math.Atan2(dx, dz);
            double x = ElfWispJobRules.ClearOfEyeLine(num, yaw, wisp.Ahead, 20.0, 6.0) - num;
            wisp.Slide = ElfWispJobRules.SlideStep(wisp.Slide, Math.IEEERemainder(x, Math.PI * 2.0), 60.0, dt);
        }
    }

    private void BeginGap(AmbientWisp wisp)
    {
        ElfWispJobSettings jobs = look.Jobs;
        wisp.GapUntil = now + ElfWispJobRules.Between(jobs.GapMin, jobs.GapMax, api.World.Rand.NextDouble());
    }

    private void MoveLantern(RFMechanicsConfig cfg, AmbientWisp wisp, double dt)
    {
        wisp.Calm = ElfWispAwarenessRules.Follow(wisp.Calm, 1.0, dt, cfg.ElfWispFollowLag);
        if (wisp.GapUntil > 0.0)
        {
            if (!(now < wisp.GapUntil))
            {
                wisp.GapUntil = 0.0;
                NewLanternSpot(wisp);
                LanternTarget(wisp, out var x, out var y, out var z);
                wisp.Position.Set(x, y, z);
                wisp.Born = now;
                PlaceWisp(wisp);
                wisp.LastX = wisp.At.X;
                wisp.LastZ = wisp.At.Z;
                wisp.Vx = (wisp.Vz = 0.0);
            }
        }
        else
        {
            ElfWispJobSettings jobs = look.Jobs;
            SlideLantern(wisp, dt);
            LanternTarget(wisp, out var x2, out var y2, out var z2);
            double num = x2 - wisp.Position.X;
            double num2 = y2 - wisp.Position.Y;
            double num3 = z2 - wisp.Position.Z;
            double distance = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
            double num4 = Math.Min(ElfWispAwarenessRules.Follow(0.0, 1.0, dt, jobs.LanternLag), ElfWispAwarenessRules.StepShare(distance, 1.5 + bodySpeed, dt));
            wisp.Position.Add(num * num4, num2 * num4, num3 * num4);
        }
    }

    private void OfferLantern()
    {
        if (!(lanternLevel <= 0.0) && !(calmShow <= 0.0) && lightPlaced)
        {
            double scale = ((lights.Forced >= 0) ? 1.0 : (visuals.LightScale * lightDay));
            double lightRange = ElfWispRules.LightIntensity(lanternLevel * calmShow, 1.0, lanternRadius, scale);
            lights.Offer(-1, -1.0, shines: true, lanternLight.X, lanternLight.Y, lanternLight.Z, wispLook.HaloR, wispLook.HaloG, wispLook.HaloB, lightRange);
        }
    }

    private string JobStats()
    {
        int num = 0;
        int num2 = 0;
        int num3 = 0;
        int num4 = 0;
        foreach (AmbientWisp item in ambient)
        {
            if (!item.Anchor)
            {
                switch (item.Job)
                {
                case ElfWispJob.Seeker:
                    num2++;
                    break;
                case ElfWispJob.Wanderer:
                    num3++;
                    break;
                case ElfWispJob.Lantern:
                    num4++;
                    break;
                default:
                    num++;
                    break;
                }
            }
        }
        return $"jobs: keepers {num}, seekers {num2}, wanderers {num3}, lantern {num4}, calm-hidden {(calmHidden ? "yes" : "no")}";
    }

    private void ClearSongs()
    {
        for (int i = 0; i < joiners.Length; i++)
        {
            joiners[i] = null;
        }
        joinerCount = (harmonyCount = (dittyCount = (dittyIndex = 0)));
        joinCheckAt = (harmonyAt = (dittyAt = 0.0));
        joinSongStart = -1.0;
    }

    private void UpdateSongs(RFMechanicsConfig cfg, float[] view)
    {
        ElfWispSongSettings song = look.Song;
        if (songVoice == null)
        {
            songVoice = api.ModLoader.GetModSystem<ElfSongVoiceModSystem>();
        }
        ElfSongVoiceModSystem.OwnSongInfo ownSongInfo = songVoice?.OwnSong;
        if (calmHidden || leaving)
        {
            ReleaseJoiners();
        }
        else if (ownSongInfo == null || ElfWispSongRules.JoinExpired(now - ownSongInfo.StartSeconds))
        {
            EndJoiners(song);
        }
        else
        {
            TickJoin(song, ownSongInfo, view);
        }
        TickDitty(cfg, song, ownSongInfo != null);
    }

    private void ReleaseJoiners()
    {
        for (int i = 0; i < joiners.Length; i++)
        {
            if (joiners[i] != null)
            {
                Unjoin(joiners[i]);
            }
            joiners[i] = null;
        }
        joinerCount = (harmonyCount = 0);
        joinCheckAt = (harmonyAt = 0.0);
        joinSongStart = -1.0;
    }

    private void Unjoin(AmbientWisp wisp)
    {
        wisp.Joined = false;
        wisp.LeaveAt = (wisp.JoinNextAt = 0.0);
        wisp.JoinGoalN = 0;
        if (double.IsFinite(wisp.Life))
        {
            double num = now - wisp.Held * wisp.Life;
            wisp.Skew += num - wisp.Born;
            wisp.Born = num;
        }
    }

    private void EndJoiners(ElfWispSongSettings song)
    {
        for (int num = joinerCount - 1; num >= 0; num--)
        {
            AmbientWisp ambientWisp = joiners[num];
            if (ambientWisp.LeaveAt == 0.0)
            {
                ambientWisp.LeaveAt = now + ElfWispSongRules.LingerSeconds(song, ambientWisp.Serial);
            }
            else if (ElfWispSongRules.LingerDone(now, ambientWisp.LeaveAt))
            {
                Unjoin(ambientWisp);
                joiners[num] = joiners[--joinerCount];
                joiners[joinerCount] = null;
            }
        }
        harmonyCount = ((joinerCount != 0) ? harmonyCount : 0);
        joinCheckAt = (harmonyAt = 0.0);
        if (joinerCount == 0)
        {
            joinSongStart = -1.0;
        }
    }

    private void TickJoin(ElfWispSongSettings song, ElfSongVoiceModSystem.OwnSongInfo own, float[] view)
    {
        if (own.StartSeconds != joinSongStart)
        {
            joinSongStart = own.StartSeconds;
            SetSongSite(own, view);
            for (int i = 0; i < joinerCount; i++)
            {
                joiners[i].LeaveAt = 0.0;
                joiners[i].JoinGoalN = 0;
                joiners[i].JoinNextAt = now;
            }
        }
        if (joinerCount < ElfWispSongRules.JoinCount(song) && now >= joinCheckAt)
        {
            joinCheckAt = now + 2.0;
            TakeJoiners(song);
        }
        if (joinerCount != 0 && own.Audible && !(now < harmonyAt))
        {
            if (harmonyAt != 0.0)
            {
                Harmonize(song, own);
            }
            harmonyAt = now + ElfWispSongRules.HarmonyGap(song, own.Seed, harmonyCount++);
        }
    }

    private void SetSongSite(ElfSongVoiceModSystem.OwnSongInfo own, float[] view)
    {
        if (own.HasSite)
        {
            joinSiteX = own.SiteX;
            joinSiteY = own.SiteY;
            joinSiteZ = own.SiteZ;
            return;
        }
        double yaw2;
        if (WatchfulnessAmbientRules.ViewYaw(0f - view[2], 0f - view[10], out var yaw))
        {
            yaw2 = yaw;
        }
        else
        {
            yaw2 = ((self != null) ? ((double)self.Pos.Yaw) : double.NaN);
        }
        ElfWispSongRules.FallbackSite(body.X, body.Y, body.Z, yaw2, own.Seed, out joinSiteX, out joinSiteY, out joinSiteZ);
    }

    private void TakeJoiners(ElfWispSongSettings song)
    {
        double y = ((self == null) ? (body.Y + 1.0) : ElfWispAwarenessRules.CentreY(body.Y, self.SelectionBox.Y1, self.SelectionBox.Y2));
        while (joinerCount < ElfWispSongRules.JoinCount(song))
        {
            AmbientWisp ambientWisp = null;
            double num = double.PositiveInfinity;
            foreach (AmbientWisp item in ambient)
            {
                if (!item.Joined && !item.Fading && !item.Anchor && !item.Summoned && !(item.Called >= 0.0) && !(item.GapUntil > 0.0) && (item.Job == ElfWispJob.Keeper || item.Job == ElfWispJob.Wanderer))
                {
                    double num2 = item.At.DistanceTo(body.X, y, body.Z);
                    if (num2 < num && ElfWispSongRules.CanJoin(num2, joinerCount, song))
                    {
                        ambientWisp = item;
                        num = num2;
                    }
                }
            }
            if (ambientWisp == null)
            {
                break;
            }
            Join(ambientWisp);
        }
    }

    private void Join(AmbientWisp wisp)
    {
        wisp.Joined = true;
        wisp.LeaveAt = 0.0;
        wisp.JoinGoalN = 0;
        wisp.JoinNextAt = now;
        wisp.JoinDart = true;
        wisp.Follow.Set(wisp.Position.X, wisp.Position.Y, wisp.Position.Z);
        wisp.Held = ((double.IsFinite(wisp.Life) && wisp.Life > 0.0) ? Math.Min(1.0, (now - wisp.Born) / wisp.Life) : 0.0);
        joiners[joinerCount++] = wisp;
    }

    private void PickGoal(ElfWispSongSettings song, AmbientWisp wisp)
    {
        int num = wisp.JoinGoalN++;
        bool flag = ElfWispSongRules.IsDart(song, wisp.Serial, num);
        double dx;
        double dy;
        double dz;
        if (flag)
        {
            ElfWispSongRules.DartGoal(song, wisp.Serial, num, wisp.Follow.X - joinSiteX, wisp.Follow.Y - joinSiteY, wisp.Follow.Z - joinSiteZ, out dx, out dy, out dz);
        }
        else
        {
            ElfWispSongRules.RoamGoal(song, wisp.Serial, num, out dx, out dy, out dz);
        }
        wisp.JoinGx = dx;
        wisp.JoinGy = dy;
        wisp.JoinGz = dz;
        wisp.JoinDart = flag || num == 0;
    }

    private void MoveJoined(RFMechanicsConfig cfg, AmbientWisp wisp, double dt)
    {
        ElfWispSongSettings song = look.Song;
        wisp.Held = ElfWispAwarenessRules.HoldAge(wisp.Held, dt, look.AmbientFadeIn, look.AmbientFadeOut);
        if (wisp.JoinNextAt > 0.0 && now >= wisp.JoinNextAt)
        {
            wisp.JoinNextAt = 0.0;
            PickGoal(song, wisp);
        }
        if (wisp.JoinNextAt == 0.0)
        {
            double num = joinSiteX + wisp.JoinGx - wisp.Follow.X;
            double num2 = joinSiteY + wisp.JoinGy - wisp.Follow.Y;
            double num3 = joinSiteZ + wisp.JoinGz - wisp.Follow.Z;
            double num4 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
            if (num4 < 0.3)
            {
                int num5 = wisp.JoinGoalN - 1;
                wisp.JoinNextAt = now + ElfWispSongRules.HoldSeconds(song, wisp.Serial, num5, num5 > 0 && ElfWispSongRules.IsDart(song, wisp.Serial, num5));
            }
            else
            {
                double num6 = ElfWispAwarenessRules.StepShare(num4, Math.Min(1.5, ElfWispSongRules.ApproachSpeed(ElfWispSongRules.TravelSpeed(song, wisp.JoinDart), num4)), dt);
                wisp.Follow.Add(num * num6, num2 * num6, num3 * num6);
            }
        }
        double lag = 0.5;
        wisp.Position.Set(ElfWispAwarenessRules.Follow(wisp.Position.X, wisp.Follow.X, dt, lag), ElfWispAwarenessRules.Follow(wisp.Position.Y, wisp.Follow.Y, dt, lag), ElfWispAwarenessRules.Follow(wisp.Position.Z, wisp.Follow.Z, dt, lag));
    }

    private void Harmonize(ElfWispSongSettings song, ElfSongVoiceModSystem.OwnSongInfo own)
    {
        AmbientWisp ambientWisp = joiners[harmonyCount % joinerCount];
        int scaleSemitones = ElfWispSongRules.HarmonySemitones(own.Seed, ElfWispSongRules.SongNote(now - own.StartSeconds, own.NoteSeconds));
        double pitch = ElfSongVoiceRules.NotePitch(1.0, own.Semitones, scaleSemitones);
        chimes.Play(new AssetLocation(song.Sound), pitch, ElfWispSongRules.HarmonyVolume(song, own.Volume), song.SoundRange, ambientWisp.At.X, ambientWisp.At.Y, ambientWisp.At.Z);
    }

    private void TickDitty(RFMechanicsConfig cfg, ElfWispSongSettings song, bool ownSong)
    {
        if (dittyAt == 0.0)
        {
            dittyAt = now + ElfWispSongRules.Interval(song, api.World.Rand.Next());
        }
        if (ElfWispSongRules.Silent(calmHidden, leaving, chimes.Playing(now), ownSong))
        {
            dittyCount = 0;
            dittyAt = Math.Max(dittyAt, now + 1.0);
            return;
        }
        AmbientWisp ambientWisp = null;
        double best = double.PositiveInfinity;
        foreach (AmbientWisp item in ambient)
        {
            if (!item.Fading && !item.Anchor && !item.Summoned && !(item.Called >= 0.0) && !(item.GapUntil > 0.0))
            {
                double num = item.At.DistanceTo(body.X, body.Y, body.Z);
                if (ElfWispSongRules.Closer(num, best, song.Range))
                {
                    best = num;
                    ambientWisp = item;
                }
            }
        }
        if (dittyCount > 0)
        {
            if (!(now < dittyStart + ElfWispSongRules.NoteDelay(song, dittySeed, dittyIndex)))
            {
                int semitones = ElfSongVoiceRules.NoteSemitones(dittyWalk, dittyIndex);
                if (ambientWisp != null)
                {
                    chimes.Play(new AssetLocation(song.Sound), ElfWispChimeRules.Pitch(semitones), dittyVolume, song.SoundRange, ambientWisp.At.X, ambientWisp.At.Y, ambientWisp.At.Z);
                }
                if (++dittyIndex >= dittyCount)
                {
                    dittyCount = 0;
                }
            }
        }
        else if (!(now < dittyAt) && ambientWisp != null)
        {
            dittySeed = api.World.Rand.Next();
            dittyCount = ElfWispSongRules.Notes(song, dittySeed);
            dittyVolume = ElfWispSongRules.Volume(song, dittySeed);
            dittyWalk = ElfWispSongRules.Walk(WispSeason(cfg, out var _), look.Chime, dittySeed);
            dittyIndex = 0;
            dittyStart = now;
            dittyAt = now + ElfWispSongRules.Interval(song, api.World.Rand.Next());
        }
    }

    private void ClearAmbient()
    {
        ambient.Clear();
        anchors.Clear();
        ClearJobs();
        ClearSongs();
        ambientSpawnAt = (ambientCheckAt = (ambientLast = 0.0));
    }

    private void UpdateAmbient(RFMechanicsConfig cfg, float[] view)
    {
        if (!cfg.EnableElfAmbientWisps)
        {
            ClearAmbient();
            return;
        }
        if (Redesign)
        {
            UpdateWisps(cfg, view);
            return;
        }
        for (int num = ambient.Count - 1; num >= 0; num--)
        {
            if (now - ambient[num].Born >= ambient[num].Life)
            {
                ambient.RemoveAt(num);
            }
        }
        if (now >= ambientCheckAt)
        {
            ambientCheckAt = now + 0.1;
            for (int num2 = ambient.Count - 1; num2 >= 0; num2--)
            {
                AmbientPosition(ambient[num2], ambientAt);
                if (Occupied(ambientAt) != 0 || !ClearRay(ambientAt.X, ambientAt.Y, ambientAt.Z))
                {
                    ambient.RemoveAt(num2);
                }
            }
        }
        if (ambientSpawnAt == 0.0)
        {
            ambientSpawnAt = now + 1.0;
        }
        if (!(now < ambientSpawnAt) && !calmHidden)
        {
            bool flag = ambient.Count >= WatchfulnessAmbientRules.Cap(cfg.ElfAmbientWispMax, patienceRamp) || TrySpawn(cfg, view);
            ambientSpawnAt = now + (flag ? WatchfulnessAmbientRules.Interval(cfg.ElfAmbientWispIntervalMin, cfg.ElfAmbientWispIntervalMax, api.World.Rand.NextDouble(), patienceRamp) : 0.5);
        }
    }

    private void AmbientPosition(AmbientWisp wisp, Vec3d to)
    {
        double num = now - wisp.Born;
        CardinalSenseRules.Drift(wisp.Yaw, wisp.Speed, Math.Min(num, wisp.DriftSeconds), out var dx, out var dz);
        to.Set(wisp.Position.X + dx, wisp.Position.Y + WatchfulnessAmbientRules.Bob(wisp.Serial, num, look.BobAmplitude, look.BobFrequency, look.BobPhaseStep), wisp.Position.Z + dz);
    }

    private bool TrySpawn(RFMechanicsConfig cfg, float[] view)
    {
        Random rand = api.World.Rand;
        bool haveView = WatchfulnessAmbientRules.ViewYaw(0f - view[2], 0f - view[10], out var yaw);
        for (int i = 0; i < 3; i++)
        {
            double yaw2 = WatchfulnessAmbientRules.Yaw(haveView, yaw, rand.NextDouble(), rand.NextDouble());
            double distance = WatchfulnessAmbientRules.Distance(cfg.ElfAmbientWispMinRange, cfg.ElfAmbientWispMaxRange, rand.NextDouble());
            if (SpawnAt(cfg, yaw2, distance))
            {
                return true;
            }
        }
        return false;
    }

    private int SpawnInView(RFMechanicsConfig cfg, int count)
    {
        Random rand = api.World.Rand;
        float[] cameraMatrixOriginf = api.Render.CameraMatrixOriginf;
        if (!WatchfulnessAmbientRules.ViewYaw(0f - cameraMatrixOriginf[2], 0f - cameraMatrixOriginf[10], out var yaw))
        {
            return 0;
        }
        int num = 0;
        for (int i = 0; i < count; i++)
        {
            if (ambient.Count >= 64)
            {
                break;
            }
            double num2 = ((count == 1) ? 0.0 : ((2.0 * (double)i / (double)(count - 1) - 1.0) * 0.7));
            for (int j = 0; j < 3; j++)
            {
                if (SpawnAt(cfg, yaw + num2, 6.0 + 6.0 * rand.NextDouble()))
                {
                    List<AmbientWisp> list = ambient;
                    list[list.Count - 1].Summoned = true;
                    num++;
                    break;
                }
            }
        }
        return num;
    }

    private double WispYear(RFMechanicsConfig? cfg)
    {
        ElfSeason? forceSeason = visuals.ForceSeason;
        if (forceSeason.HasValue)
        {
            ElfSeason valueOrDefault = forceSeason.GetValueOrDefault();
            return ElfWispRules.SeasonMidpoint(valueOrDefault);
        }
        if (cfg == null || !cfg.EnableElfSeasonFeel)
        {
            return ElfWispRules.SeasonMidpoint(ElfSeason.Summer);
        }
        blockPos.Set((int)body.X, (int)body.Y, (int)body.Z);
        blockPos.dimension = dimension;
        return api.World.Calendar.GetSeasonRel(blockPos);
    }

    private bool SpawnAt(RFMechanicsConfig cfg, double yaw, double distance)
    {
        Random rand = api.World.Rand;
        double num = body.X + Math.Sin(yaw) * distance;
        double num2 = body.Z + Math.Cos(yaw) * distance;
        if (!OpenAirAbove(num, num2, WatchfulnessAmbientRules.Height(rand.NextDouble(), look.AmbientHeightMin, look.AmbientHeightSpan), out var y))
        {
            return false;
        }
        if (!ClearRay(num, y, num2))
        {
            return false;
        }
        AmbientWisp ambientWisp = NewAmbient(cfg, num, y, num2);
        if (CardinalSenseRules.IsDriftWisp(ambientWisp.Serial) && NearestTree(ambientWisp.Position, out var bearing, out var distance2))
        {
            ambientWisp.Yaw = WatchfulnessAmbientRules.TreeYaw(ambientWisp.Serial, bearing);
            if (!WatchfulnessAmbientRules.DriftsAlong(ambientWisp.Serial))
            {
                ambientWisp.DriftSeconds = WatchfulnessAmbientRules.TowardSeconds(distance2, ambientWisp.Speed);
            }
        }
        ambient.Add(ambientWisp);
        return true;
    }

    private AmbientWisp NewAmbient(RFMechanicsConfig cfg, double x, double y, double z)
    {
        Random rand = api.World.Rand;
        AmbientWisp ambientWisp = new AmbientWisp
        {
            Born = now,
            Yaw = rand.NextDouble() * 2.0 * Math.PI,
            Speed = WatchfulnessAmbientRules.Speed(rand.NextDouble(), look.AmbientSpeedMin, look.AmbientSpeedSpan),
            Phase = rand.NextDouble() * 2.0 * Math.PI
        };
        ambientWisp.Position.Set(x, y, z);
        ambientWisp.Shines = ElfWispRules.RollLight(WispYear(cfg), rand.NextDouble(), rand.NextDouble(), ElfWatchSyncModSystem.WispSettings(cfg), out ambientWisp.LightRadius);
        ambientWisp.Life = WatchfulnessAmbientRules.Life(rand.NextDouble(), WatchfulnessPatienceRules.GlimpseLifeMultiplier(cfg.ElfPatienceGlimpseLifeMult, patienceRamp), WatchfulnessPatienceRules.MoonGlimpseLife(moonFullness, cfg.ElfMoonFullGlimpseLife), look.AmbientLifeMin, look.AmbientLifeSpan);
        PlaceWisp(ambientWisp);
        ambientWisp.LastX = ambientWisp.At.X;
        ambientWisp.LastZ = ambientWisp.At.Z;
        return ambientWisp;
    }

    private int Occupied(int x, int y, int z)
    {
        blockPos.Set(x, y % 32768, z);
        blockPos.dimension = dimension;
        IBlockAccessor blockAccessor = api.World.BlockAccessor;
        if (blockAccessor.GetChunkAtBlockPos(blockPos) == null)
        {
            return -1;
        }
        if (blockAccessor.GetBlock(blockPos, 1).Id == 0 && blockAccessor.GetBlock(blockPos, 2).Id == 0)
        {
            return 0;
        }
        return 1;
    }

    private int Occupied(Vec3d p)
    {
        return Occupied((int)Math.Floor(p.X), (int)Math.Floor(p.Y), (int)Math.Floor(p.Z));
    }

    private bool OpenAirAbove(double x, double z, double height, out double y)
    {
        y = 0.0;
        int x2 = (int)Math.Floor(x);
        int z2 = (int)Math.Floor(z);
        int num = (int)Math.Floor(body.Y) + 4;
        int num2 = int.MinValue;
        for (int num3 = num; num3 >= num - 20; num3--)
        {
            int num4 = Occupied(x2, num3, z2);
            if (num4 < 0)
            {
                return false;
            }
            if (num4 > 0)
            {
                num2 = num3;
                break;
            }
        }
        if (num2 == int.MinValue)
        {
            return false;
        }
        y = (double)(num2 + 1) + height;
        for (int i = num2 + 1; i <= (int)Math.Floor(y); i++)
        {
            if (Occupied(x2, i, z2) != 0)
            {
                return false;
            }
        }
        return true;
    }

    private bool NearestTree(Vec3d from, out double bearing, out double distance)
    {
        bearing = (distance = 0.0);
        double num = 101.0;
        double num2 = 0.0;
        double num3 = 0.0;
        int num4 = (int)Math.Floor(from.X);
        int num5 = (int)Math.Floor(from.Y);
        int num6 = (int)Math.Floor(from.Z);
        IBlockAccessor blockAccessor = api.World.BlockAccessor;
        for (int i = -10; i <= 10; i += 2)
        {
            for (int j = -10; j <= 10; j += 2)
            {
                double num7 = i * i + j * j;
                if (num7 >= num)
                {
                    continue;
                }
                for (int k = -2; k <= 8; k += 2)
                {
                    blockPos.Set(num4 + i, (num5 + k) % 32768, num6 + j);
                    blockPos.dimension = dimension;
                    if (blockAccessor.GetChunkAtBlockPos(blockPos) == null)
                    {
                        break;
                    }
                    Block block = blockAccessor.GetBlock(blockPos, 1);
                    if (block.BlockMaterial == EnumBlockMaterial.Leaves || TreeBlockClassifier.IsLivingTrunkPath(block.Code?.Path))
                    {
                        num = num7;
                        num2 = (double)(num4 + i) + 0.5;
                        num3 = (double)(num6 + j) + 0.5;
                        break;
                    }
                }
            }
        }
        if (num > 100.0)
        {
            return false;
        }
        distance = Math.Sqrt((num2 - from.X) * (num2 - from.X) + (num3 - from.Z) * (num3 - from.Z));
        if (distance < 1.0)
        {
            return false;
        }
        bearing = CardinalSenseRules.TargetYaw(from.X, from.Z, num2, num3);
        return true;
    }

    private void UpdateWisps(RFMechanicsConfig cfg, float[] view)
    {
        ElfWispMotionSettings motion = look.Motion;
        double num = ((ambientLast == 0.0) ? 0.0 : Math.Clamp(now - ambientLast, 0.0, 0.25));
        ambientLast = now;
        EntityControls entityControls = self?.Controls;
        bool sprinting = entityControls != null && entityControls.Sprint && entityControls.TriesToMove;
        if (entityControls == null || entityControls.TriesToMove || entityControls.Jump || stillSince == 0.0)
        {
            stillSince = now;
        }
        double stillSeconds = now - stillSince;
        anchors.Probe(api.World.BlockAccessor, api.World.Rand, body.X, body.Y, body.Z, dimension, cfg.ElfAmbientWispMaxRange, motion.AnchorProbes, now);
        UpdateJobs(cfg, num);
        UpdateSongs(cfg, view);
        for (int num2 = ambient.Count - 1; num2 >= 0; num2--)
        {
            AmbientWisp ambientWisp = ambient[num2];
            if (!ambientWisp.Joined && now - ambientWisp.Born >= ambientWisp.Life)
            {
                if (ambientWisp.Job != ElfWispJob.Lantern || ambientWisp.Fading)
                {
                    ambient.RemoveAt(num2);
                    continue;
                }
                if (ambientWisp.GapUntil == 0.0)
                {
                    BeginGap(ambientWisp);
                }
            }
            double alphaFactor;
            if (ambientWisp.Fading)
            {
                alphaFactor = (ambientWisp.Fade = ElfWispMotionRules.FadeStep(ambientWisp.Fade, num, ambientWisp.FadeSeconds));
                if (alphaFactor <= 0.0)
                {
                    ambient.RemoveAt(num2);
                    continue;
                }
            }
            bool flag = WatchfulnessForesightRules.Sinks(ambientWisp.Serial, rainShare, drawActive: true, CardinalSenseRules.IsDriftWisp(ambientWisp.Serial));
            ambientWisp.Droop = ElfWispMotionRules.DroopToward(ambientWisp.Droop, flag ? 1.0 : foretellStrength, num, motion.RainDroopSeconds);
            ElfWispMotionRules.RainDroop(ambientWisp.Droop, look.RainSinkDepth, motion, out var speedFactor, out alphaFactor, out var _);
            ambientWisp.Phase += ElfWispMotionRules.PhaseStep(motion.CurveSpeed, speedFactor, num);
            if (ambientWisp.Anchor)
            {
                HoldAnchor(ambientWisp, num);
            }
            else if (ambientWisp.Joined)
            {
                MoveJoined(cfg, ambientWisp, num);
            }
            else if (ambientWisp.Job == ElfWispJob.Seeker)
            {
                MoveSeeker(cfg, ambientWisp, num);
            }
            else if (ambientWisp.Job == ElfWispJob.Lantern)
            {
                MoveLantern(cfg, ambientWisp, num);
            }
            else if (ambientWisp.Called >= 0.0)
            {
                FlyWisp(cfg, ambientWisp, num);
            }
            else
            {
                if (now - ambientWisp.Born < ambientWisp.DriftSeconds)
                {
                    CardinalSenseRules.Drift(ambientWisp.Yaw, ambientWisp.Speed * speedFactor, num, out var dx, out var dz);
                    ambientWisp.Position.Add(dx, 0.0, dz);
                }
                if (ambientWisp.Job != ElfWispJob.Wanderer)
                {
                    ElfWispMotionRules.Approach(ambientWisp.Position.X, ambientWisp.Position.Z, body.X, body.Z, camera.X, camera.Z, stillSeconds, sprinting, num, motion, out var dx2, out var dz2);
                    ambientWisp.Position.Add(dx2, 0.0, dz2);
                }
            }
            PlaceWisp(ambientWisp);
            UpdateVeil(ambientWisp, num);
            if (num > 0.0)
            {
                double num3 = Math.Min(1.0, num * 8.0);
                ambientWisp.Vx += ((ambientWisp.At.X - ambientWisp.LastX) / num - ambientWisp.Vx) * num3;
                ambientWisp.Vz += ((ambientWisp.At.Z - ambientWisp.LastZ) / num - ambientWisp.Vz) * num3;
            }
            ambientWisp.LastX = ambientWisp.At.X;
            ambientWisp.LastZ = ambientWisp.At.Z;
        }
        if (now < ambientCheckAt)
        {
            return;
        }
        ambientCheckAt = now + 0.1;
        int num4 = 0;
        int num5 = 0;
        AmbientWisp ambientWisp2 = null;
        AmbientWisp ambientWisp3 = null;
        seeking.Clear();
        foreach (AmbientWisp item in ambient)
        {
            if (item.Fading || item.Anchor)
            {
                continue;
            }
            if (item.Joined)
            {
                num4++;
                if (Occupied(item.At) != 0)
                {
                    item.JoinNextAt = now;
                }
            }
            else if (item.Job == ElfWispJob.Lantern)
            {
                num4++;
                if (item.GapUntil == 0.0 && (Occupied(item.At) != 0 || !ClearRay(item.At.X, item.At.Y, item.At.Z)))
                {
                    BeginGap(item);
                }
            }
            else if (item.Job == ElfWispJob.Seeker && !SeekerKeeps(cfg, item))
            {
                ReleaseSeeker(item, look.Awareness.Fade);
            }
            else if (Occupied(item.At) != 0 || !ClearRay(item.At.X, item.At.Y, item.At.Z))
            {
                if (item.Job == ElfWispJob.Seeker)
                {
                    ReleaseSeeker(item, motion.TerrainFade);
                }
                else
                {
                    FadeWisp(item, motion.TerrainFade);
                }
            }
            else
            {
                if (item.Summoned || item.Called >= 0.0)
                {
                    continue;
                }
                num4++;
                if (item.Job == ElfWispJob.Seeker)
                {
                    num5++;
                    seeking.Add(item.SeekId);
                    if (ambientWisp3 == null || item.Born < ambientWisp3.Born)
                    {
                        ambientWisp3 = item;
                    }
                }
                else if (ambientWisp2 == null || item.Born < ambientWisp2.Born)
                {
                    ambientWisp2 = item;
                }
            }
        }
        ElfSeason season = WispSeason(cfg, out var _);
        bool isDay = ElfWispLookRules.IsDay(api.World.Calendar.GetDayLightStrength(body.X, body.Z), underLeaves, look.Wisp);
        ambientTarget = ElfWispRules.TargetAmbientCount(WispYear(cfg), patienceRamp, moonFullness, isDay, ElfWatchSyncModSystem.WispSettings(cfg));
        int num6 = ElfWispJobRules.SeekerCap(cfg.ElfWispSeekerMax, ambientTarget);
        if (num5 > num6 && ambientWisp3 != null)
        {
            ReleaseSeeker(ambientWisp3, look.Awareness.Fade);
            num5--;
            num4--;
        }
        seekerCount = num5;
        bool flag2 = ElfWispMotionRules.Excess(num4, ambientTarget) > 0;
        if (flag2 && ambientWisp2 != null)
        {
            FadeWisp(ambientWisp2, motion.OverFade);
        }
        Entity entity = ((calmHidden || num5 >= num6) ? null : NextSeekTarget());
        if (entity != null && !flag2 && num4 >= ambientTarget && ambientWisp2 != null)
        {
            FadeWisp(ambientWisp2, motion.OverFade);
        }
        if (ambientSpawnAt == 0.0)
        {
            ambientSpawnAt = now + 1.0;
        }
        else if (!calmHidden && num4 < ambientTarget && now >= ambientSpawnAt)
        {
            bool flag3 = SpawnJobWisp(cfg, view, season, entity);
            ambientSpawnAt = now + (flag3 ? motion.SpawnSeconds : 0.5);
        }
    }

    private bool CallWisp(RFMechanicsConfig cfg, Sample target, float[] view)
    {
        if (!cfg.EnableElfAmbientWisps || calmHidden || spotted.Contains(target.Entity.EntityId))
        {
            return false;
        }
        foreach (AmbientWisp item in ambient)
        {
            if (item.Called >= 0.0 && !item.Fading && item.Target == target)
            {
                return true;
            }
        }
        ElfWispAwarenessSettings awareness = look.Awareness;
        Cuboidf selectionBox = target.Entity.SelectionBox;
        Position(target.Entity, flyAt);
        double x = flyAt.X;
        double num = ElfWispAwarenessRules.TopY(flyAt.Y, selectionBox.Y2) + ElfWispAwarenessRules.HoverHeight(awareness.HoverHeight);
        double z = flyAt.Z;
        AmbientWisp ambientWisp = null;
        double num2 = double.PositiveInfinity;
        foreach (AmbientWisp item2 in ambient)
        {
            double num3 = item2.At.DistanceTo(x, num, z);
            bool summoned = item2.Summoned || item2.Anchor || item2.Joined || item2.Job == ElfWispJob.Seeker || item2.Job == ElfWispJob.Lantern;
            if (num3 < num2 && ElfWispAwarenessRules.CanTake(item2.Fading, summoned, item2.Called >= 0.0, num3, awareness.Reach))
            {
                ambientWisp = item2;
                num2 = num3;
            }
        }
        if (ambientWisp != null)
        {
            ambientWisp.Held = Math.Min(1.0, (now - ambientWisp.Born) / ambientWisp.Life);
        }
        else if ((ambientWisp = EdgeWisp(cfg, x, num, z, view)) == null)
        {
            return false;
        }
        ambientWisp.Target = target;
        ambientWisp.Called = (ambientWisp.StageAt = now);
        ambientWisp.Stage = ElfWispAwarenessStage.Approach;
        ambientWisp.Glow = 1.0;
        ambientWisp.Follow.Set(x, num, z);
        ambientWisp.Life = ElfWispAwarenessRules.LifeFor(now - ambientWisp.Born, ambientWisp.Life, awareness.Fade);
        return true;
    }

    internal bool AuditionChime(string sound, double volume, out string failure)
    {
        failure = "";
        if (calmHidden)
        {
            failure = "The calm is broken, so wisps and their chimes are hidden.";
            return false;
        }
        Entity entity = api.World.Player?.Entity;
        if (entity == null)
        {
            failure = "No player in the world yet.";
            return false;
        }
        float[] cameraMatrixOriginf = api.Render.CameraMatrixOriginf;
        if (!WatchfulnessAmbientRules.ViewYaw(0f - cameraMatrixOriginf[2], 0f - cameraMatrixOriginf[10], out var yaw))
        {
            failure = "Look less steeply up or down, then try again.";
            return false;
        }
        double x = entity.Pos.X + Math.Sin(yaw) * 4.0;
        double y = entity.Pos.Y + entity.LocalEyePos.Y;
        double z = entity.Pos.Z + Math.Cos(yaw) * 4.0;
        RFMechanicsConfig settings = sync.Settings;
        ElfSeason season = visuals.ForceSeason ?? ElfSeason.Summer;
        if (!visuals.ForceSeason.HasValue && settings != null && settings.EnableElfSeasonFeel)
        {
            blockPos.Set((int)entity.Pos.X, (int)entity.Pos.Y, (int)entity.Pos.Z);
            blockPos.dimension = entity.Pos.Dimension;
            season = ElfSeasons.Effective(settings, api.World, blockPos);
        }
        if (chimes.Audition(sound, season, visuals.Current.Chime, volume, x, y, z))
        {
            return true;
        }
        failure = "Nothing played (volume 0 or no position).";
        return false;
    }

    private void HoldAnchor(AmbientWisp wisp, double dt)
    {
        wisp.Held = ElfWispAwarenessRules.HoldAge(wisp.Held, dt, look.AmbientFadeIn, look.AmbientFadeOut);
        double dx = 0.0;
        double dz = 0.0;
        if (wisp.AnchorDrifts)
        {
            ElfWispMotionRules.AnchorDrift(wisp.Serial, now - wisp.Born, look.Motion.CurveAmount, out dx, out dz);
        }
        wisp.Position.Set(wisp.Home.X + dx, wisp.Home.Y, wisp.Home.Z + dz);
    }

    private int AnchorCount()
    {
        int num = 0;
        foreach (AmbientWisp item in ambient)
        {
            if (item.Anchor)
            {
                num++;
            }
        }
        return num;
    }

    internal TextCommandResult PlaceAnchor(bool drifts)
    {
        RFMechanicsConfig settings = sync.Settings;
        if (failed)
        {
            return TextCommandResult.Error("Watchfulness renderer unavailable; check the client log.");
        }
        if (!Redesign)
        {
            return TextCommandResult.Error("Test wisps need EnableElfWispRedesign.");
        }
        if (settings != null && settings.EnableElfWatchfulness && stance.Active)
        {
            EntityPlayer? entityPlayer = self;
            if (entityPlayer != null && entityPlayer.GetBehavior<PlayerRaceBehavior>()?.Race == PlayerRace.Elf && haveBody)
            {
                if (!settings.EnableElfAmbientWisps)
                {
                    return TextCommandResult.Error("Ambient wisps are off.");
                }
                if (!ElfWispRules.CanAddAnchor(AnchorCount()))
                {
                    return TextCommandResult.Error($"There are already {AnchorCount()} test wisps (at most {8}); .rfwispanchor clear removes them.");
                }
                if (ambient.Count >= 64)
                {
                    return TextCommandResult.Error("The wisp list is full; try again in a moment.");
                }
                float[] cameraMatrixOriginf = api.Render.CameraMatrixOriginf;
                if (!WatchfulnessAmbientRules.ViewYaw(0f - cameraMatrixOriginf[2], 0f - cameraMatrixOriginf[10], out var yaw))
                {
                    return TextCommandResult.Error("Look less steeply up or down, then try again.");
                }
                double x = body.X + Math.Sin(yaw) * 4.0;
                double y = body.Y + self.LocalEyePos.Y;
                double z = body.Z + Math.Cos(yaw) * 4.0;
                AmbientWisp ambientWisp = NewAmbient(settings, x, y, z);
                ambientWisp.Anchor = true;
                ambientWisp.AnchorDrifts = drifts;
                ambientWisp.Calm = ((!drifts) ? 1 : 0);
                ambientWisp.Life = double.PositiveInfinity;
                ambientWisp.Held = 0.0;
                ambientWisp.Home.Set(x, y, z);
                ambient.Add(ambientWisp);
                return TextCommandResult.Success($"Test wisp {AnchorCount()}/{8} fixed 4 blocks ahead, {(drifts ? "drifting within 2 blocks" : "hovering")}. It stays until .rfwispanchor clear, leaving the stance or a relog.");
            }
        }
        return TextCommandResult.Error("Enable elf Watchfulness first (Ctrl+H or your stance binding).");
    }

    internal TextCommandResult ToggleAnchorLights()
    {
        int num = 0;
        bool flag = false;
        foreach (AmbientWisp item in ambient)
        {
            if (item.Anchor)
            {
                num++;
                flag |= item.Shines;
            }
        }
        if (num == 0)
        {
            return TextCommandResult.Error("No test wisps; .rfwispanchor places one.");
        }
        foreach (AmbientWisp item2 in ambient)
        {
            if (item2.Anchor)
            {
                item2.Shines = !flag;
                if (item2.Shines && item2.LightRadius <= 0.0)
                {
                    item2.LightRadius = 3.0;
                }
            }
        }
        return TextCommandResult.Success(flag ? $"Light off on {num} test wisps." : $"Light on for {num} test wisps; like natural wisps it shows at dusk, at night and under leaves, or at any time with .rfwisplight 1.");
    }

    internal TextCommandResult ClearAnchors()
    {
        int value = ambient.RemoveAll((AmbientWisp wisp) => wisp.Anchor);
        return TextCommandResult.Success($"Removed {value} test wisps.");
    }

    private AmbientWisp? EdgeWisp(RFMechanicsConfig cfg, double cx, double cy, double cz, float[] view)
    {
        if (ambient.Count >= 64 || !WatchfulnessAmbientRules.ViewYaw(0f - view[2], 0f - view[10], out var yaw))
        {
            return null;
        }
        double num = Math.Sqrt((cx - body.X) * (cx - body.X) + (cz - body.Z) * (cz - body.Z));
        double num2 = ElfWispAwarenessRules.EdgeYaw(yaw, CardinalSenseRules.TargetYaw(body.X, body.Z, cx, cz), 0.7);
        int num3 = 0;
        while (num3 < 2)
        {
            double x = body.X + Math.Sin(num2) * num;
            double z = body.Z + Math.Cos(num2) * num;
            AmbientWisp ambientWisp = NewAmbient(cfg, x, cy, z);
            if (Occupied(ambientWisp.At) == 0 && ClearRay(ambientWisp.At.X, ambientWisp.At.Y, ambientWisp.At.Z))
            {
                ambientWisp.Held = 0.0;
                ambient.Add(ambientWisp);
                return ambientWisp;
            }
            num3++;
            num2 = 2.0 * yaw - num2;
        }
        return null;
    }

    private void FlyWisp(RFMechanicsConfig cfg, AmbientWisp wisp, double dt)
    {
        ElfWispAwarenessSettings awareness = look.Awareness;
        double elfWispFollowLag = cfg.ElfWispFollowLag;
        wisp.Held = ElfWispAwarenessRules.HoldAge(wisp.Held, dt, look.AmbientFadeIn, look.AmbientFadeOut);
        Sample target = wisp.Target;
        bool flag = target != null && Valid(target.Entity);
        if (flag)
        {
            Position(target.Entity, flyAt);
            flag = (double)flyAt.SquareDistanceTo(body) <= radius * radius;
        }
        double num = 0.0;
        double num2 = 0.0;
        double num3 = 0.0;
        double num4 = 0.0;
        if (flag)
        {
            double target2 = ElfWispAwarenessRules.TopY(flyAt.Y, target.Entity.SelectionBox.Y2) + ElfWispAwarenessRules.HoverHeight(awareness.HoverHeight);
            wisp.Follow.Set(ElfWispAwarenessRules.Follow(wisp.Follow.X, flyAt.X, dt, elfWispFollowLag), ElfWispAwarenessRules.Follow(wisp.Follow.Y, target2, dt, elfWispFollowLag), ElfWispAwarenessRules.Follow(wisp.Follow.Z, flyAt.Z, dt, elfWispFollowLag));
            num = wisp.Follow.X - wisp.Position.X;
            num2 = wisp.Follow.Y - wisp.Position.Y;
            num3 = wisp.Follow.Z - wisp.Position.Z;
            num4 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
        }
        long num5 = (flag ? target.Entity.EntityId : 0);
        bool flag2 = flag && spotted.Contains(num5);
        bool visible = flag && wisp.Stage == ElfWispAwarenessStage.Approach && num4 <= 0.5 && ClearRay(flyAt.X, ElfWispAwarenessRules.CentreY(flyAt.Y, target.Entity.SelectionBox.Y1, target.Entity.SelectionBox.Y2), flyAt.Z);
        ElfWispAwarenessStage elfWispAwarenessStage = ElfWispAwarenessRules.Next(wisp.Stage, flag, flag2, visible, num4, now - wisp.StageAt, awareness.LoopSeconds, wisp.HoverSeconds, awareness.AckSeconds);
        if (elfWispAwarenessStage != wisp.Stage)
        {
            EnterStage(cfg, wisp, elfWispAwarenessStage, num5);
        }
        double num6 = now - wisp.StageAt;
        wisp.Pulse = ElfWispAwarenessRules.Follow(wisp.Pulse, ElfWispAwarenessRules.PulseTarget(wisp.Stage, flag, flag2), dt, 0.3);
        if (wisp.Stage == ElfWispAwarenessStage.Leave)
        {
            wisp.Calm = ElfWispAwarenessRules.Follow(wisp.Calm, 0.0, dt, 1.0);
            double num7 = 0.4 * dt;
            wisp.Position.Add(Math.Sin(wisp.Yaw) * num7, 0.15 * dt, Math.Cos(wisp.Yaw) * num7);
            wisp.Shift.Set(ElfWispAwarenessRules.Follow(wisp.Shift.X, 0.0, dt, 0.3), ElfWispAwarenessRules.Follow(wisp.Shift.Y, 0.0, dt, 0.3), ElfWispAwarenessRules.Follow(wisp.Shift.Z, 0.0, dt, 0.3));
            wisp.Glow = ElfWispAwarenessRules.Follow(wisp.Glow, 1.0, dt, 0.3);
            return;
        }
        wisp.Calm = ElfWispAwarenessRules.Follow(wisp.Calm, 1.0, dt, elfWispFollowLag);
        if (flag)
        {
            double num8 = ElfWispAwarenessRules.StepShare(num4, ElfWispAwarenessRules.ApproachSpeed(awareness.Speed), dt);
            wisp.Position.Add(num * num8, num2 * num8, num3 * num8);
        }
        if (wisp.Stage == ElfWispAwarenessStage.Loop)
        {
            ElfWispAwarenessRules.LoopOffset(num6 / ElfWispAwarenessRules.LoopSeconds(awareness.LoopSeconds), awareness.LoopSize, wisp.LoopYaw, out var dx, out var dy, out var dz);
            wisp.Shift.Set(dx, dy, dz);
        }
        else if (wisp.Stage == ElfWispAwarenessStage.Ack)
        {
            double t = num6 / ElfWispAwarenessRules.AckSeconds(awareness.AckSeconds);
            wisp.Glow = ElfWispAwarenessRules.AckGlow(t, awareness.AckBrighten);
            wisp.Shift.Set(0.0, ElfWispAwarenessRules.AckDipOffset(t, awareness.AckDip), 0.0);
        }
        else
        {
            wisp.Shift.Set(0.0, 0.0, 0.0);
        }
    }

    private void EnterStage(RFMechanicsConfig cfg, AmbientWisp wisp, ElfWispAwarenessStage stage, long id)
    {
        wisp.Stage = stage;
        wisp.StageAt = now;
        ElfWispAwarenessSettings awareness = look.Awareness;
        switch (stage)
        {
        case ElfWispAwarenessStage.Loop:
        {
            wisp.LoopYaw = CardinalSenseRules.TargetYaw(camera.X, camera.Z, wisp.Position.X, wisp.Position.Z) + Math.PI / 2.0;
            wisp.PulseAt = now;
            wisp.HoverSeconds = ElfWispAwarenessRules.HoverSeconds(awareness.HoverMin, awareness.HoverMax, api.World.Rand.NextDouble());
            quietUntil.TryGetValue(id, out var value);
            if (cfg.ElfWispChimes && ElfWispAwarenessRules.ChimeAllowed(spotted.Contains(id), value, now))
            {
                chimes.Awareness(now, WispSeason(cfg, out var _), look.Chime, wisp.At.X, wisp.At.Y, wisp.At.Z);
            }
            quietUntil[id] = ElfWispAwarenessRules.QuietUntil(now, awareness.LoopSeconds, wisp.HoverSeconds);
            break;
        }
        case ElfWispAwarenessStage.Leave:
            wisp.Target = null;
            wisp.Yaw = CardinalSenseRules.TargetYaw(body.X, body.Z, wisp.Position.X, wisp.Position.Z);
            FadeWisp(wisp, awareness.Fade);
            break;
        }
    }

    private static void FadeWisp(AmbientWisp wisp, double seconds)
    {
        wisp.FadeSeconds = (wisp.Fading ? Math.Min(wisp.FadeSeconds, seconds) : seconds);
        wisp.Fading = true;
    }

    private void UpdateVeil(AmbientWisp wisp, double dt)
    {
        ElfWispLookSettings wisp2 = look.Wisp;
        bool flag = ElfWispLookRules.LeafVeilOn(wisp2.LeafVeil);
        if (flag && now >= wisp.VeilAt)
        {
            wisp.VeilAt = now + Math.Max(0.05, wisp2.LeafVeilCheck) * (1.0 + 0.1 * (double)(wisp.Serial % 4));
            wisp.Veiled = !ClearRay(wisp.At.X, wisp.At.Y, wisp.At.Z, leavesBlock: true);
        }
        wisp.Veil = ElfWispLookRules.EaseLevel(wisp.Veil, ElfWispLookRules.VeilTarget(flag, wisp.Veiled), dt, wisp2.LeafVeilSeconds);
    }

    private void PlaceWisp(AmbientWisp wisp)
    {
        ElfWispMotionRules.Curve(wisp.Serial, wisp.Phase, look.Motion.CurveAmount * (1.0 - wisp.Calm), out var dx, out var dy, out var dz);
        ElfWispMotionRules.RainDroop(wisp.Droop, look.RainSinkDepth, look.Motion, out var _, out var _, out var sink);
        double num = WatchfulnessAmbientRules.Bob(wisp.Serial, now - wisp.Born + wisp.Skew, look.BobAmplitude, look.BobFrequency, look.BobPhaseStep);
        wisp.At.Set(wisp.Position.X + dx + wisp.Shift.X, wisp.Position.Y + dy + num + sink + wisp.Shift.Y, wisp.Position.Z + dz + wisp.Shift.Z);
    }

    private bool SpawnNearAnchor(RFMechanicsConfig cfg, ElfSeason season)
    {
        Random rand = api.World.Rand;
        double num = ElfWispMotionRules.Roam(season, look.Motion);
        double num2 = Math.Max(cfg.ElfAmbientWispMinRange, ElfWispMotionRules.StopDistance(look.Motion));
        bool flag = (uint)(season - 2) <= 1u;
        bool wantTrunk = flag;
        for (int i = 0; i < 3; i++)
        {
            if (!anchors.Pick(rand, wantTrunk, out var ax, out var ay, out var az))
            {
                return false;
            }
            double num3 = rand.NextDouble() * 2.0 * Math.PI;
            double num4 = Math.Max(0.75, num * rand.NextDouble());
            double num5 = ax + Math.Sin(num3) * num4;
            double num6 = az + Math.Cos(num3) * num4;
            double y = ay + (rand.NextDouble() - 0.3) * Math.Min(2.0, num);
            double num7 = num5 - body.X;
            double num8 = num6 - body.Z;
            if (num7 * num7 + num8 * num8 < num2 * num2)
            {
                continue;
            }
            AmbientWisp ambientWisp = NewAmbient(cfg, num5, y, num6);
            if (Occupied(ambientWisp.At) == 0 && ClearRay(ambientWisp.At.X, ambientWisp.At.Y, ambientWisp.At.Z))
            {
                if (ambientWisp.Speed > 0.0)
                {
                    ambientWisp.DriftSeconds = num * 0.5 / ambientWisp.Speed;
                }
                ambient.Add(ambientWisp);
                return true;
            }
        }
        return false;
    }

    private void AppendAmbient(float[] view, int seasonR, int seasonG, int seasonB, double flickerShare, double flickerDepth, double flickerAmplitude)
    {
        int num = 64 - cues.Count;
        for (int i = 0; i < ambient.Count && i < num; i++)
        {
            AmbientWisp ambientWisp = ambient[i];
            if (redesignFrame)
            {
                AppendWisp(view, ambientWisp, seasonR, seasonG, seasonB, flickerShare, flickerDepth, flickerAmplitude);
                continue;
            }
            double num2 = now - ambientWisp.Born;
            double age = num2 / ambientWisp.Life;
            AmbientPosition(ambientWisp, ambientAt);
            bool isDrawWisp = CardinalSenseRules.IsDriftWisp(ambientWisp.Serial);
            bool flag = WatchfulnessForesightRules.Sinks(ambientWisp.Serial, rainShare, drawActive: true, isDrawWisp);
            bool flag2 = WatchfulnessForesightRules.Flickers(ambientWisp.Serial, flickerShare, drawActive: true, isDrawWisp);
            float alpha = (float)(WatchfulnessAmbientRules.Alpha(flicker: flag2 ? FlickerAlpha(ambientWisp.Serial, num2, flickerDepth) : 1.0, age: age, moonBrightness: moonBrightness, peakAlpha: look.AmbientAlpha, fadeIn: look.AmbientFadeIn, fadeOut: look.AmbientFadeOut) * calmShow);
            double num3 = ambientAt.X - origin.X;
            double num4 = ambientAt.Y - origin.Y;
            double num5 = ambientAt.Z - origin.Z;
            if (flag)
            {
                num4 += WatchfulnessForesightRules.SinkOffset(age, look.RainSinkDepth);
            }
            if (flag2)
            {
                FlickerOffset(ambientWisp.Serial, num2, flickerAmplitude, out var dx, out var dy, out var dz);
                num3 += dx;
                num4 += dy;
                num5 += dz;
            }
            int tr = seasonR;
            int tg = seasonG;
            int tb = seasonB;
            if (flag)
            {
                RainTint(seasonR, seasonG, seasonB, out tr, out tg, out tb);
            }
            float x = (float)((double)view[0] * num3 + (double)view[4] * num4 + (double)view[8] * num5 + (double)view[12]);
            float y = (float)((double)view[1] * num3 + (double)view[5] * num4 + (double)view[9] * num5 + (double)view[13]);
            float z = (float)((double)view[2] * num3 + (double)view[6] * num4 + (double)view[10] * num5 + (double)view[14]);
            float h = (float)(AwarenessHalfSize(ambientAt, view) * look.AmbientSizeScale);
            AddQuad(x, y, z, h, OrcSmellVisuals.MeshColor(tr, tg, tb, alpha));
        }
    }

    private void AppendWisp(float[] view, AmbientWisp wisp, int tintR, int tintG, int tintB, double flickerShare, double flickerDepth, double flickerAmplitude)
    {
        if (!(wisp.GapUntil > 0.0) && !(calmShow <= 0.0))
        {
            double num = now - wisp.Born;
            double age = ((wisp.Called >= 0.0 || wisp.Joined || wisp.Anchor || wisp.Job == ElfWispJob.Seeker) ? wisp.Held : (num / wisp.Life));
            double seconds = num + wisp.Skew;
            bool flag = WatchfulnessForesightRules.Flickers(wisp.Serial, flickerShare, drawActive: true, CardinalSenseRules.IsDriftWisp(wisp.Serial));
            double flicker = (flag ? FlickerAlpha(wisp.Serial, seconds, flickerDepth) : 1.0);
            ElfWispMotionRules.RainDroop(wisp.Droop, look.RainSinkDepth, look.Motion, out var _, out var alphaFactor, out var _);
            float num2 = (float)(WatchfulnessAmbientRules.Alpha(age, moonBrightness, flicker, look.AmbientAlpha, look.AmbientFadeIn, look.AmbientFadeOut) * wisp.Fade * alphaFactor * calmShow);
            double num3 = (flag ? (WatchfulnessAmbientRules.Alpha(age, moonBrightness, 1.0, look.AmbientAlpha, look.AmbientFadeIn, look.AmbientFadeOut) * wisp.Fade * alphaFactor * calmShow) : ((double)num2));
            num2 *= (float)wisp.Veil;
            num2 = Math.Min(1f, num2 * (float)wisp.Glow);
            num3 *= wisp.Glow;
            double num4 = wisp.At.X - origin.X;
            double num5 = wisp.At.Y - origin.Y;
            double num6 = wisp.At.Z - origin.Z;
            if (flag)
            {
                FlickerOffset(wisp.Serial, seconds, flickerAmplitude, out var dx, out var dy, out var dz);
                num4 += dx;
                num5 += dy;
                num6 += dz;
            }
            float num7 = (float)(AwarenessHalfSize(wisp.At, view) * look.AmbientSizeScale);
            if (wisp.Pulse > 0.001)
            {
                num7 *= (float)ElfWispAwarenessRules.PulseScale(look.Awareness.PulseAmount, look.Awareness.PulseHz, now - wisp.PulseAt, wisp.Pulse);
            }
            OfferLight(wisp.Serial, wisp.Shines, wisp.LightRadius, num4, num5, num6, num3, tintR, tintG, tintB);
            if (lights.Failed && wisp.Shines)
            {
                num2 = Math.Min(1f, num2 * 1.6f);
            }
            AddWisp(view, num4, num5, num6, wisp.Vx, wisp.Vz, num7, num2, tintR, tintG, tintB, wisp.Serial, seconds, wisp.Droop >= look.Motion.DripDroop);
        }
    }
    private bool LoadShader()
    {
        shader?.Dispose();
        shader = api.Shader.NewShaderProgram();
        shader.VertexShader = api.Shader.NewShader(EnumShaderType.VertexShader);
        shader.FragmentShader = api.Shader.NewShader(EnumShaderType.FragmentShader);
        shader.AssetDomain = "rfmechanics";
        // Reuse only the soft radial billboard shader, never scent's moving particle lifecycle.
        api.Shader.RegisterFileShaderProgram("rfwatchfulness", shader);
        failed = !shader.Compile();
        return !failed;
    }
    internal void Clear()
    {
        testRequested = (previewRequested = (glimpseRequested = false));
        glimpses.Clear();
        samples.Clear();
        cues.Clear();
        remove.Clear();
        haveBody = false;
        ClearAmbient();
        foretell.Reset();
        foretellStrength = 0.0;
        chimes.Reset();
        lights.RemoveAllLights();
        wasActive = (leaving = false);
        canopyBlendAt = double.NegativeInfinity;
        sampleAt = (refreshAt = (focusAt = 0.0));
    }
    internal TextCommandResult RequestTest()
    {
        if (failed) return TextCommandResult.Error("Watchfulness renderer unavailable; check the client log.");
        if (!stance.Active || api.World.Player?.Entity?.GetBehavior<PlayerRaceBehavior>()?.Race != PlayerRace.Elf)
            return TextCommandResult.Error("Enable elf Watchfulness first (Ctrl+H or your stance binding).");
        testRequested = true;
        StartTrace();
        return TextCommandResult.Success("Testing on the next movement sample: up to 64 tracked visible targets, 5–40 blocks at default range. Cooldowns bypassed once.");
    }
    private static double Setting(double value, double fallback, double min, double max)
        => double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    private static double CurrentHealth(EntityPlayer player)
    {
        return ((double?)player.WatchedAttributes.GetTreeAttribute("health")?.TryGetFloat("currenthealth")) ?? double.NaN;
    }

    private void UpdatePatience(RFMechanicsConfig cfg, EntityPlayer player, float deltaTime)
    {
        EntityControls controls = player.Controls;
        double rate = WatchfulnessPatienceRules.Rate(controls.FloorSitting, cfg.ElfPatienceSittingSeconds, cfg.ElfPatienceSeconds);
        patience.Advance(deltaTime, body.X, body.Y, body.Z, controls.Jump || !player.OnGround, CurrentHealth(player), controls.Sprint && controls.TriesToMove, cfg.EnableElfPatienceWhileMoving, rate);
        double ramp = visuals.ForcePatience ?? WatchfulnessPatienceRules.Ramp(cfg.EnableElfPatience, patience.Seconds, cfg.ElfPatienceSeconds);
        double fullness = visuals.ForceMoon ?? WatchfulnessPatienceRules.MoonFullness(cfg.EnableElfMoon, api.World.Calendar.MoonPhaseExact);
        radius = WatchfulnessPatienceRules.Radius(Setting(cfg.WatchfulnessRadius, 40.0, 10.0, 128.0), cfg.ElfPatienceMaxRadius, ramp);
        glimpseCap = WatchfulnessPatienceRules.GlimpseCap(cfg.WatchfulnessGlimpseCap, cfg.ElfPatienceMaxGlimpses, ramp);
        glimpseLife = WatchfulnessPatienceRules.GlimpseLife(cfg.ElfGlimpseBaseLife, WatchfulnessPatienceRules.GlimpseLifeMultiplier(cfg.ElfPatienceGlimpseLifeMult, ramp), WatchfulnessPatienceRules.MoonGlimpseLife(fullness, cfg.ElfMoonFullGlimpseLife));
        moonBrightness = WatchfulnessPatienceRules.MoonBrightness(fullness, cfg.ElfMoonFullBrightness);
        patienceRamp = ramp;
        moonFullness = fullness;
    }
    private static void Position(Entity e, Vec3d to) => to.Set(e.Pos.X, e.Pos.InternalY, e.Pos.Z);

    private void UpdateForesight(RFMechanicsConfig cfg)
    {
        rainShare = (stormAmount = 0.0);
        if (!cfg.EnableElfForesight || foresightFailed)
        {
            foresightAt = (rainAtHours = double.NaN);
            return;
        }
        try
        {
            IClientGameCalendar calendar = api.World.Calendar;
            double totalHours = calendar.TotalHours;
            double num = WatchfulnessForesightRules.ClampRainHours(cfg.ElfForesightRainHours);
            if (weather == null)
            {
                weather = api.ModLoader.GetModSystem<WeatherSystemBase>();
            }
            if (weather == null || dimension != 0)
            {
                rainAtHours = (foresightAt = double.NaN);
            }
            else
            {
                if (WatchfulnessForesightRules.ShouldResample(totalHours, foresightAt, body.SquareDistanceTo(foresightFrom)))
                {
                    double totalDays = calendar.TotalDays;
                    double num2 = 1.0 / (double)Math.Max(1f, calendar.HoursPerDay);
                    int num3 = WatchfulnessForesightRules.SampleCount(num);
                    for (int i = 0; i < num3; i++)
                    {
                        rainSamples[i] = weather.GetPrecipitation(body.X, body.Y, body.Z, totalDays + (double)i * num2);
                    }
                    int num4 = WatchfulnessForesightRules.NearestRainHour(rainSamples, num3, 0.15);
                    rainAtHours = ((num4 < 0) ? double.NaN : (totalHours + (double)num4));
                    foresightAt = totalHours;
                    foresightFrom.Set(body);
                }
                rainShare = WatchfulnessForesightRules.RainShare(rainAtHours - totalHours, num);
            }
            if (stability == null)
            {
                stability = api.ModLoader.GetModSystem<SystemTemporalStability>();
            }
            TemporalStormRunTimeData temporalStormRunTimeData = stability?.StormData;
            if (temporalStormRunTimeData != null && api.World.Config.GetString("temporalStorms") != "off")
            {
                stormAmount = WatchfulnessForesightRules.StormAmount(temporalStormRunTimeData.nowStormActive, temporalStormRunTimeData.nextStormTotalDays - calendar.TotalDays, cfg.ElfForesightStormDays, (int)temporalStormRunTimeData.nextStormStrength);
            }
        }
        catch (Exception ex)
        {
            foresightFailed = true;
            rainShare = (stormAmount = 0.0);
            api.Logger.Warning("[rfmechanics] Elf foresight disabled: {0}", ex.Message);
        }
    }
    private bool Valid(Entity e) => e != self && e.Alive && !e.ShouldDespawn
        && e.Pos.Dimension == dimension && api.World.LoadedEntities.TryGetValue(e.EntityId, out var loaded)
        && ReferenceEquals(e, loaded);
    private bool Visit(Entity e)
    {
        visited++;
        if (Valid(e) && e is EntityAgent)
        {
            Position(e, point);
            if (point.SquareDistanceTo(body) <= radius * radius)
            {
                if (!samples.TryGetValue(e.EntityId, out var sample) && samples.Count < CandidateCap)
                {
                    sample = new Sample { Entity = e, Time = now, NextCue = now + api.World.Rand.NextDouble() * 1.2,
                        AwarenessEligible = e is EntityPlayer || OrcSmellClassifier.IsSmellableFauna(e) };
                    sample.Position.Set(point);
                    samples.Add(e.EntityId, sample);
                }
                if (sample != null) sample.Generation = generation;
            }
        }
        return visited < QueryBudget;
    }
    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (failed)
        {
            return;
        }
        try
        {
            look = visuals.Current;
            int num = statAt;
            statAt = (statAt + 1) % 120;
            statCount = Math.Min(statCount + 1, 120);
            frameMs[num] = deltaTime * 1000f;
            wispMs[num] = 0.0;
            RFMechanicsConfig settings = sync.Settings;
            self = api.World.Player?.Entity;
            if (stance.Active)
            {
                wasActive = true;
                leaving = false;
            }
            else if (wasActive)
            {
                wasActive = false;
                leaving = settings != null && settings.EnableElfAmbientWisps && settings.EnableElfWispRedesign;
                if (leaving)
                {
                    glimpses.Clear();
                }
            }
            if (settings != null && settings.EnableElfWatchfulness && (stance.Active || leaving))
            {
                EntityPlayer? entityPlayer = self;
                if (entityPlayer != null && entityPlayer.Alive)
                {
                    PlayerRaceBehavior? behavior = self.GetBehavior<PlayerRaceBehavior>();
                    if (behavior != null && behavior.Race == PlayerRace.Elf && !api.IsGamePaused)
                    {
                        now = (double)api.World.ElapsedMilliseconds / 1000.0;
                        volumeCells = 0;
                        Position(self, body);
                        if (leaving)
                        {
                            patience.Reset();
                            sign.Advance(settings, 0.0, deltaTime, self);
                        }
                        else
                        {
                            UpdatePatience(settings, self, deltaTime);
                            sign.Advance(settings, patienceRamp, deltaTime, self);
                        }
                        UpdateForesight(settings);
                        if (haveBody && (dimension != self.Pos.Dimension || body.SquareDistanceTo(lastBody) > 4f || (double)deltaTime > 0.5))
                        {
                            Clear();
                        }
                        dimension = self.Pos.Dimension;
                        lastBody.Set(body);
                        haveBody = true;
                        origin.Set(self.CameraPos);
                        float[] cameraMatrixOriginf = api.Render.CameraMatrixOriginf;
                        for (int i = 0; i < 16; i++)
                        {
                            projection[i] = (float)api.Render.PerspectiveProjectionMat[i];
                        }
                        camera.Set(origin.X - (double)(cameraMatrixOriginf[0] * cameraMatrixOriginf[12] + cameraMatrixOriginf[1] * cameraMatrixOriginf[13] + cameraMatrixOriginf[2] * cameraMatrixOriginf[14]), origin.Y - (double)(cameraMatrixOriginf[4] * cameraMatrixOriginf[12] + cameraMatrixOriginf[5] * cameraMatrixOriginf[13] + cameraMatrixOriginf[6] * cameraMatrixOriginf[14]), origin.Z - (double)(cameraMatrixOriginf[8] * cameraMatrixOriginf[12] + cameraMatrixOriginf[9] * cameraMatrixOriginf[13] + cameraMatrixOriginf[10] * cameraMatrixOriginf[14]));
                        if (!leaving && now >= refreshAt)
                        {
                            refreshAt = now + 1.0;
                            generation++;
                            visited = 0;
                            partitions.WalkEntities(body.X, body.Y, body.Z, radius, visitor, null, EnumEntitySearchType.Creatures);
                            remove.Clear();
                            foreach (KeyValuePair<long, Sample> sample in samples)
                            {
                                if (sample.Value.Generation != generation || !Valid(sample.Value.Entity))
                                {
                                    remove.Add(sample.Key);
                                }
                            }
                            foreach (long item in remove)
                            {
                                samples.Remove(item);
                            }
                        }
                        if (!leaving && now >= sampleAt)
                        {
                            sampleAt = now + 0.1;
                            SampleMovement(settings, cameraMatrixOriginf);
                            SampleFocus(settings, cameraMatrixOriginf);
                        }
                        if (previewRequested && now > previewDeadline)
                        {
                            previewRequested = false;
                        }
                        if (previewRequested && api.Input.MouseGrabbed && !Zooming && !leaving)
                        {
                            previewRequested = false;
                            StartTrace();
                            PreviewAwareness(cameraMatrixOriginf);
                        }
                        for (int num2 = cues.Count - 1; num2 >= 0; num2--)
                        {
                            Cue cue = cues[num2];
                            string text = ((now - cue.Born >= look.CueLife) ? "expired" : null);
                            if (Zooming)
                            {
                                text = "racial zoom entered";
                            }
                            if (cue.Source != null)
                            {
                                Position(cue.Source.Entity, point);
                                if (!Valid(cue.Source.Entity))
                                {
                                    text = "invalid/dead/despawned";
                                }
                                else if (point.SquareDistanceTo(cue.Source.Position) > 4f)
                                {
                                    text = "teleport";
                                }
                            }
                            if (text == null && !OnScreen(cue.Position, cameraMatrixOriginf))
                            {
                                text = "off-screen";
                            }
                            if (text == null && !Visible(cue.Position, cameraMatrixOriginf))
                            {
                                text = "occlusion/size";
                            }
                            if (text == null && !cue.Flown)
                            {
                                UpdateCueVeil(cue, Math.Clamp(deltaTime, 0.0, 0.25));
                            }
                            if (text != null)
                            {
                                if (cue.Traced)
                                {
                                    Trace($"awareness retired={text} submitted={cue.Submitted} age={now - cue.Born:0.000}s");
                                }
                                cues.RemoveAt(num2);
                            }
                        }
                        foretellStrength = ((Redesign && settings.EnableElfAmbientWisps) ? foretell.Strength(settings, look.Motion, body, dimension, now) : 0.0);
                        double dt = Math.Clamp(deltaTime, 0.0, 0.25);
                        UpdateCalm(settings, dt);
                        UpdateAmbient(settings, cameraMatrixOriginf);
                        long timestamp = Stopwatch.GetTimestamp();
                        Draw(cameraMatrixOriginf);
                        DrawGlimpses(cameraMatrixOriginf, deltaTime);
                        OfferLantern();
                        if (Redesign)
                        {
                            lights.Update(LightCap(), dt, now, look.Wisp.LightEase);
                        }
                        else
                        {
                            lights.RemoveAllLights();
                        }
                        if (ElfWispJobRules.LeaveDone(leaving, calmShow))
                        {
                            Clear();
                            calmShow = 1.0;
                        }
                        wispMs[num] = (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
                        if (settings.WatchfulnessDiagnostics && now >= logAt)
                        {
                            logAt = now + 5.0;
                            traceBudget = 160;
                            api.Logger.Notification("[rfmechanics] Watchfulness candidates={0}, queryVisits={1}/256, live={2}/8, visibilityChecks={3}, emitted={4}, peakVolumeVoxels={5}/8192, glimpses={6}/{7}, radius={8:0.0}, patience={9:0}s (5s)", samples.Count, visited, cues.Count, checks, emitted, peakVolumeCells, glimpses.Count, glimpseCap, radius, patience.Seconds);
                            checks = (emitted = 0);
                            peakVolumeCells = 0;
                        }
                        return;
                    }
                }
            }
            if (!api.IsGamePaused)
            {
                patience.Reset();
                sign.Advance(settings, 0.0, deltaTime, self);
            }
            Clear();
        }
        catch (Exception ex)
        {
            failed = true;
            Clear();
            sign.Stop();
            api.Logger.Error("[rfmechanics] Watchfulness renderer disabled: {0}", ex);
        }
    }
    private void SampleMovement(RFMechanicsConfig cfg, float[] view)
    {
        bool flag = testRequested;
        testRequested = false;
        if (flag)
        {
            cues.Clear();
        }
        int num = 0;
        int num2 = 0;
        int num3 = 0;
        double num4 = Setting(cfg.WatchfulnessMinimumSpeed, 0.2, 0.05, 5.0);
        double num5 = Setting(cfg.WatchfulnessCooldownMinimumSeconds, 5.0, 5.0, 60.0);
        double num6 = Setting(cfg.WatchfulnessCooldownMaximumSeconds, 15.0, num5, 120.0);
        int num7 = 0;
        int num8 = (flag ? 64 : 8);
        remove.Clear();
        foreach (long key in samples.Keys)
        {
            remove.Add(key);
        }
        int count = remove.Count;
        for (int i = 0; i < count; i++)
        {
            num7 = (cursor + i) % count;
            Sample s = samples[remove[num7]];
            if (!Valid(s.Entity))
            {
                continue;
            }
            Position(s.Entity, point);
            double num9 = now - s.Time;
            double num10 = point.DistanceTo(s.Position);
            if (num9 > 0.5 || num10 > 2.0 || (num9 > 0.0 && num10 / num9 > 15.0))
            {
                s.NextCue = now + api.World.Rand.NextDouble() * 1.2;
                s.WasOnScreen = false;
                s.Observation = 0.0;
                glimpses.RemoveAll((Glimpse g) => g.Source == s);
                for (int num11 = cues.Count - 1; num11 >= 0; num11--)
                {
                    if (cues[num11].Source == s)
                    {
                        cues.RemoveAt(num11);
                    }
                }
            }
            bool flag2 = num9 >= 0.05 && num9 <= 0.5 && num10 >= 0.025 && num10 <= 2.0 && num10 / num9 <= 15.0 && num10 / num9 >= num4;
            if (flag2)
            {
                num2++;
            }
            s.Position.Set(point);
            s.Time = now;
            point.Y += Math.Clamp((double)s.Entity.SelectionBox.Y2 * 0.5, 0.8, 1.2);
            bool wasOnScreen = s.WasOnScreen;
            s.WasOnScreen = OnScreen(point, view);
            if (flag2 && s.WasOnScreen)
            {
                num3++;
            }
            if (!s.AwarenessEligible || (Redesign && spotted.Contains(s.Entity.EntityId)) || Zooming || !flag2 || (!flag && now < s.NextCue) || cues.Count >= (flag ? 64 : 8) || num8 <= 0 || point.SquareDistanceTo(body) <= 25f || (double)point.SquareDistanceTo(body) > radius * radius || !wasOnScreen || !s.WasOnScreen)
            {
                continue;
            }
            num8--;
            if (!Visible(point, view))
            {
                continue;
            }
            Cue cue = new Cue
            {
                Source = s,
                Born = now,
                Traced = Tracing
            };
            cue.Position.Set(point);
            cues.Add(cue);
            if (cue.Traced)
            {
                Trace($"awareness emitted distance={point.DistanceTo(body):0.0}m (not pixel proof)");
            }
            if (Redesign && CallWisp(cfg, s, view))
            {
                cue.Flown = true;
                if (cue.Traced)
                {
                    Trace("awareness wisp called");
                }
            }
            num++;
            s.NextCue = now + num5 + api.World.Rand.NextDouble() * (num6 - num5);
            emitted++;
        }
        cursor = ((count != 0) ? ((cursor + 8) % count) : 0);
        if (flag)
        {
            string text = $"Watchfulness test: {num} cued, {count} tracked, {num2} moving, {num3} moving on screen. Range 5–{radius:0} blocks; walls block. Discovery capped at 256 visits.";
            api.ShowChatMessage(text);
            api.Logger.Notification("[rfmechanics] {0}", text);
        }
    }
    private bool OnScreen(Vec3d p, float[] view)
    {
        double x = p.X-origin.X, y = p.Y-origin.Y, z = p.Z-origin.Z;
        double vx = view[0]*x+view[4]*y+view[8]*z+view[12];
        double vy = view[1]*x+view[5]*y+view[9]*z+view[13];
        double vz = view[2]*x+view[6]*y+view[10]*z+view[14];
        double w = projection[3]*vx+projection[7]*vy+projection[11]*vz+projection[15];
        return w > 0 && Math.Abs(projection[0]*vx+projection[4]*vy+projection[8]*vz+projection[12]) < w
            && Math.Abs(projection[1]*vx+projection[5]*vy+projection[9]*vz+projection[13]) < w;
    }
    private bool Visible(Vec3d p, float[] view)
    {
        checks++;
        if (!ClearRay(p.X, p.Y, p.Z))
        {
            return false;
        }
        double num = AwarenessHalfSize(p, view);
        double num2 = num * ((double)Math.Abs(view[0]) + look.HeightRatio * (double)Math.Abs(view[1])) + 0.002;
        double num3 = num * ((double)Math.Abs(view[4]) + look.HeightRatio * (double)Math.Abs(view[5])) + 0.002;
        double num4 = num * ((double)Math.Abs(view[8]) + look.HeightRatio * (double)Math.Abs(view[9])) + 0.002;
        string reason;
        return ClearVolume(p.X - num2, p.Y - num3, p.Z - num4, p.X + num2, p.Y + num3, p.Z + num4, out reason);
    }

    private bool ClearRay(double tx, double ty, double tz, bool leavesBlock = false)
    {
        double num = tx - camera.X;
        double num2 = ty - camera.Y;
        double num3 = tz - camera.Z;
        int num4 = (int)Math.Floor(camera.X);
        int num5 = (int)Math.Floor(camera.Y);
        int num6 = (int)Math.Floor(camera.Z);
        int num7 = (int)Math.Floor(tx);
        int num8 = (int)Math.Floor(ty);
        int num9 = (int)Math.Floor(tz);
        int num10 = Math.Sign(num);
        int num11 = Math.Sign(num2);
        int num12 = Math.Sign(num3);
        double num13 = ((num == 0.0) ? double.PositiveInfinity : Math.Abs(1.0 / num));
        double num14 = ((num2 == 0.0) ? double.PositiveInfinity : Math.Abs(1.0 / num2));
        double num15 = ((num3 == 0.0) ? double.PositiveInfinity : Math.Abs(1.0 / num3));
        double num16 = ((num == 0.0) ? double.PositiveInfinity : (((double)(num4 + ((num10 > 0) ? 1 : 0)) - camera.X) / num));
        double num17 = ((num2 == 0.0) ? double.PositiveInfinity : (((double)(num5 + ((num11 > 0) ? 1 : 0)) - camera.Y) / num2));
        double num18 = ((num3 == 0.0) ? double.PositiveInfinity : (((double)(num6 + ((num12 > 0) ? 1 : 0)) - camera.Z) / num3));
        for (int i = 0; i < 192; i++)
        {
            blockPos.Set(num4, num5 % 32768, num6);
            blockPos.dimension = dimension;
            IBlockAccessor blockAccessor = api.World.BlockAccessor;
            if (blockAccessor.GetChunkAtBlockPos(blockPos) == null)
            {
                return false;
            }
            Block block = blockAccessor.GetBlock(blockPos, 1);
            EnumBlockMaterial blockMaterial = block.BlockMaterial;
            bool flag = num4 == num7 && num5 == num8 && num6 == num9;
            if (block.Id != 0 && blockMaterial != EnumBlockMaterial.Air && (blockMaterial != EnumBlockMaterial.Leaves || (leavesBlock && !flag)) && blockMaterial != EnumBlockMaterial.Plant && blockMaterial != EnumBlockMaterial.Water && blockMaterial != EnumBlockMaterial.Lava && blockMaterial != EnumBlockMaterial.Fire)
            {
                return false;
            }
            if (flag)
            {
                return true;
            }
            if (num16 <= num17 && num16 <= num18)
            {
                num4 += num10;
                num16 += num13;
            }
            else if (num17 <= num18)
            {
                num5 += num11;
                num17 += num14;
            }
            else
            {
                num6 += num12;
                num18 += num15;
            }
        }
        return false;
    }

    private void UpdateCueVeil(Cue cue, double dt)
    {
        ElfWispLookSettings wisp = look.Wisp;
        bool flag = ElfWispLookRules.LeafVeilOn(wisp.LeafVeil);
        if (flag && now >= cue.VeilAt)
        {
            cue.VeilAt = now + Math.Max(0.05, wisp.LeafVeilCheck);
            cue.Veiled = !ClearRay(cue.Position.X, cue.Position.Y, cue.Position.Z, leavesBlock: true);
        }
        cue.Veil = ElfWispLookRules.EaseLevel(cue.Veil, ElfWispLookRules.VeilTarget(flag, cue.Veiled), dt, wisp.LeafVeilSeconds);
    }
    private void Draw(float[] view)
    {
        if ((cues.Count == 0 && ambient.Count == 0) || shader == null)
        {
            return;
        }
        using (new WatchfulnessRenderState(api))
        {
            DrawCues(view);
        }
    }
    private void DrawCues(float[] view)
    {
        if ((cues.Count == 0 && ambient.Count == 0) || shader == null)
        {
            return;
        }
        mesh.Clear();
        bool flag = (redesignFrame = Redesign);
        int r = look.OffTint[0];
        int g = look.OffTint[1];
        int b = look.OffTint[2];
        RFMechanicsConfig settings = sync.Settings;
        ElfSeason? forceSeason = visuals.ForceSeason;
        if (forceSeason.HasValue)
        {
            ElfSeason valueOrDefault = forceSeason.GetValueOrDefault();
            look.SeasonTint(valueOrDefault, out r, out g, out b);
        }
        else if (settings != null && settings.EnableElfSeasonFeel)
        {
            blockPos.Set((int)body.X, (int)body.Y, (int)body.Z);
            blockPos.dimension = dimension;
            look.SeasonTint(ElfSeasons.Effective(settings, api.World, blockPos), out r, out g, out b);
        }
        if (flag)
        {
            PrepareWisp(settings);
            r = wispLook.HaloR;
            g = wispLook.HaloG;
            b = wispLook.HaloB;
        }
        ElfSenseTuning tuning = sense.Tuning;
        bool flag2 = tuning.Enabled && !CardinalSenseRules.InsideHideRadius(body.X, body.Z, tuning.X, tuning.Z, settings?.ElfSenseHideRadius ?? 3.0);
        double yaw = (flag2 ? CardinalSenseRules.TargetYaw(body.X, body.Z, tuning.X, tuning.Z) : 0.0);
        int num = r;
        int num2 = g;
        int num3 = b;
        double num4 = WatchfulnessForesightRules.StormScale(stormAmount, look.FlickerShareMin, look.FlickerShareSpan);
        double num5 = WatchfulnessForesightRules.StormScale(stormAmount, look.FlickerDepthMin, look.FlickerDepthSpan);
        double num6 = WatchfulnessForesightRules.StormScale(stormAmount, look.JitterAmplitudeMin, look.JitterAmplitudeSpan);
        foreach (Cue cue in cues)
        {
            if (cue.Flown)
            {
                continue;
            }
            double num7 = (now - cue.Born) / look.CueLife;
            double num8 = cue.Position.DistanceTo(body);
            double num9 = ((cue.Source == null) ? 1.0 : Math.Clamp((num8 - look.CueNearFadeStart) / look.CueNearFadeLength, 0.0, 1.0));
            double num10 = ((cue.Source == null) ? 1.0 : Math.Clamp((radius - num8) / (radius * look.CueFarFadeShare), 0.0, 1.0));
            bool flag3 = flag2 && CardinalSenseRules.IsDriftWisp(cue.Serial);
            bool flag4 = WatchfulnessForesightRules.Sinks(cue.Serial, rainShare, flag2, flag3);
            bool flag5 = WatchfulnessForesightRules.Flickers(cue.Serial, num4, flag2, flag3);
            double num11 = (flag5 ? FlickerAlpha(cue.Serial, now - cue.Born, num5) : 1.0);
            float num12 = (float)WatchfulnessPatienceRules.ClampAlpha(look.CueAlpha * Math.Sin(Math.PI * num7) * num9 * num10 * moonBrightness * num11 * calmShow);
            double num13 = cue.Position.X - origin.X;
            double num14 = cue.Position.Y - origin.Y;
            double num15 = cue.Position.Z - origin.Z;
            if (flag3)
            {
                CardinalSenseRules.Drift(yaw, 1.2, now - cue.Born, out var dx, out var dz);
                num13 += dx;
                num15 += dz;
            }
            if (flag4)
            {
                num14 += WatchfulnessForesightRules.SinkOffset(num7, look.RainSinkDepth);
            }
            if (flag5)
            {
                FlickerOffset(cue.Serial, now - cue.Born, num6, out var dx2, out var dy, out var dz2);
                num13 += dx2;
                num14 += dy;
                num15 += dz2;
            }
            r = num;
            g = num2;
            b = num3;
            if (flag4)
            {
                RainTint(num, num2, num3, out r, out g, out b);
            }
            float num16 = (float)((double)view[0] * num13 + (double)view[4] * num14 + (double)view[8] * num15 + (double)view[12]);
            float num17 = (float)((double)view[1] * num13 + (double)view[5] * num14 + (double)view[9] * num15 + (double)view[13]);
            float num18 = (float)((double)view[2] * num13 + (double)view[6] * num14 + (double)view[10] * num15 + (double)view[14]);
            float num19 = (float)AwarenessHalfSize(cue.Position, view);
            if (cue.Traced && (!cue.Submitted || (!cue.PeakLogged && num7 >= 0.45)))
            {
                double num20 = projection[11] * num18 + projection[15];
                Trace($"awareness retained -> submitting ndc=({(double)(projection[0] * num16) / num20:0.000},{(double)(projection[5] * num17) / num20:0.000}), size={(double)(num19 * projection[0]) / num20 * (double)api.Render.FrameWidth:0.0}px, alpha={num12:0.000}, z={num18:0.00}, perspective11={projection[11]:0.0}, current11={api.Render.CurrentProjectionMatrix[11]:0.0}, origin=({origin.X:0.0},{origin.Y:0.0},{origin.Z:0.0})");
                if (num7 >= 0.45)
                {
                    cue.PeakLogged = true;
                }
            }
            if (flag)
            {
                double dx3 = 0.0;
                double dz3 = 0.0;
                if (flag3)
                {
                    CardinalSenseRules.Drift(yaw, 1.2, 1.0, out dx3, out dz3);
                }
                AddWisp(view, num13, num14, num15, dx3, dz3, num19, (double)num12 * cue.Veil, r, g, b, cue.Serial, now - cue.Born);
            }
            else
            {
                int color = OrcSmellVisuals.MeshColor(r, g, b, num12);
                AddQuad(num16, num17, num18, num19, color);
            }
        }
        AppendAmbient(view, num, num2, num3, num4, num5, num6);
        if (meshRef == null)
        {
            int verticesCount = mesh.VerticesCount;
            int indicesCount = mesh.IndicesCount;
            mesh.VerticesCount = 1280;
            mesh.IndicesCount = 1920;
            meshRef = api.Render.UploadMesh(mesh);
            mesh.VerticesCount = verticesCount;
            mesh.IndicesCount = indicesCount;
        }
        api.Render.UpdateMesh(meshRef, mesh);
        if (flag)
        {
            WatchfulnessRenderState.BeginWisp();
        }
        else
        {
            WatchfulnessRenderState.BeginCue();
        }
        IShaderProgram currentActiveShader = api.Render.CurrentActiveShader;
        currentActiveShader?.Stop();
        try
        {
            shader.Use();
            shader.UniformMatrix("projectionMatrix", projection);
            if (flag)
            {
                look.ApplyWispShader(shader);
            }
            else
            {
                look.ApplyCueShader(shader);
            }
            api.Render.RenderMesh(meshRef);
            if (flag)
            {
                shader.Stop();
                DrawCores(view);
            }
            foreach (Cue cue2 in cues)
            {
                if (cue2.Traced && !cue2.Submitted)
                {
                    Trace($"awareness mesh submitted vertices={mesh.VerticesCount}, indices={mesh.IndicesCount}; framebuffer visibility unverified");
                }
                cue2.Submitted = true;
            }
        }
        finally
        {
            shader.Stop();
            currentActiveShader?.Use();
        }
    }

    private void AddQuad(float x, float y, float z, float h, int color)
    {
        AddRect(x, y, z, h, h * (float)look.HeightRatio, color);
    }

    private void AddRect(float x, float y, float z, float h, float v, int color)
    {
        int verticesCount = mesh.VerticesCount;
        mesh.AddVertex(x - h, y - v, z, 0f, 0f, color);
        mesh.AddVertex(x + h, y - v, z, 1f, 0f, color);
        mesh.AddVertex(x + h, y + v, z, 1f, 1f, color);
        mesh.AddVertex(x - h, y + v, z, 0f, 1f, color);
        mesh.AddIndex(verticesCount);
        mesh.AddIndex(verticesCount + 1);
        mesh.AddIndex(verticesCount + 2);
        mesh.AddIndex(verticesCount);
        mesh.AddIndex(verticesCount + 2);
        mesh.AddIndex(verticesCount + 3);
    }

    private ElfSeason WispSeason(RFMechanicsConfig? cfg, out bool seasonFeel)
    {
        seasonFeel = visuals.ForceSeason.HasValue || (cfg?.EnableElfSeasonFeel ?? false);
        ElfSeason? forceSeason = visuals.ForceSeason;
        if (forceSeason.HasValue)
        {
            return forceSeason.GetValueOrDefault();
        }
        if (!seasonFeel)
        {
            return ElfSeason.Summer;
        }
        blockPos.Set((int)body.X, (int)body.Y, (int)body.Z);
        blockPos.dimension = dimension;
        return ElfSeasons.Effective(cfg, api.World, blockPos);
    }

    private void PrepareWisp(RFMechanicsConfig? cfg)
    {
        ElfSeason season = WispSeason(cfg, out var seasonFeel);
        if (now >= canopyAt)
        {
            underLeaves = ElfWispLookRules.StableCanopy(underLeaves, UnderLeaves(), ref canopyPending, Math.Min(1.0, now - canopySampled));
            canopySampled = now;
            canopyAt = now + 0.1;
        }
        if (double.IsNegativeInfinity(canopyBlendAt))
        {
            canopyBlend = (underLeaves ? 1 : 0);
        }
        canopyBlend = ElfWispLookRules.EaseLevel(canopyBlend, underLeaves ? 1 : 0, Math.Min(0.25, now - canopyBlendAt), look.Wisp.LightEase);
        canopyBlendAt = now;
        double daylight = api.World.Calendar.GetDayLightStrength(body.X, body.Z);
        ElfWispLookRules.Pick(season, seasonFeel, moonFullness, daylight, canopyBlend, look.Wisp, wispLook);
        lightDay = ElfWispLookRules.LightDayFactor(daylight, canopyBlend, look.Wisp);
        coreCount = 0;
        sparkleChance = (sparkles.On ? sparkles.FrameChance(now, look.SparkleRate) : 0.0);
    }

    private bool UnderLeaves()
    {
        IBlockAccessor blockAccessor = api.World.BlockAccessor;
        int x = (int)Math.Floor(body.X);
        int num = (int)Math.Floor(body.Y) + 2;
        int z = (int)Math.Floor(body.Z);
        for (int i = 0; i < look.CanopyBlocks; i++)
        {
            blockPos.Set(x, (num + i) % 32768, z);
            blockPos.dimension = dimension;
            if (blockAccessor.GetBlock(blockPos, 1).BlockMaterial == EnumBlockMaterial.Leaves)
            {
                return true;
            }
        }
        return false;
    }

    private void AddWisp(float[] view, double px, double py, double pz, double vx, double vz, double h, double alpha, int r, int g, int b, int serial, double seconds, bool drip = false)
    {
        if (mesh.VerticesCount + 20 <= 1280)
        {
            double num = h * look.HaloSize * wispLook.Scale;
            double num2 = alpha * wispLook.Fade;
            py += look.CoreBob * Math.Sin(Math.PI * 2.0 * look.CoreBobHz * seconds + (double)serial);
            double num3 = Math.Sqrt(vx * vx + vz * vz);
            double num4 = 0.0 - vx;
            double num5 = look.TailRise;
            double num6 = 0.0 - vz;
            double num7 = Math.Sqrt(num4 * num4 + num5 * num5 + num6 * num6);
            if (num7 > 1E-06)
            {
                num4 /= num7;
                num5 /= num7;
                num6 /= num7;
            }
            double num8 = num * Math.Min(look.TailMax, look.TailLength + look.TailSpeedLength * num3);
            for (int num9 = 3; num9 >= 1; num9--)
            {
                double num10 = num8 * (double)num9 / 3.0;
                float h2 = (float)(num * Math.Pow(look.TailTaper, num9));
                AddView(view, px + num4 * num10, py + num5 * num10, pz + num6 * num10, h2, OrcSmellVisuals.MeshColor(r, g, b, (float)(num2 * wispLook.HaloAlpha * Math.Pow(look.TailFade, num9))));
            }
            AddView(view, px, py, pz, (float)num, OrcSmellVisuals.MeshColor(r, g, b, (float)(num2 * wispLook.HaloAlpha)));
            double num11 = num * look.CoreSize;
            double num12 = num2 * look.CoreAlpha;
            if (core.Available && coreCount < coreDraws.Length)
            {
                coreDraws[coreCount++] = new CoreDraw
                {
                    X = px,
                    Y = py,
                    Z = pz,
                    Size = num11,
                    Spin = look.CoreSpin * seconds + (double)serial,
                    Alpha = num12
                };
            }
            else
            {
                AddView(view, px, py, pz, (float)num11, OrcSmellVisuals.MeshColor(wispLook.CoreR, wispLook.CoreG, wispLook.CoreB, (float)num12));
            }
            if ((sparkleChance > 0.0) & drip)
            {
                sparkles.Drip(origin.X + px + num4 * num8, origin.Y + py + num5 * num8, origin.Z + pz + num6 * num8, sparkleChance, r, g, b, num2 * wispLook.HaloAlpha, look);
            }
            else if (sparkleChance > 0.0)
            {
                sparkles.Emit(origin.X + px, origin.Y + py, origin.Z + pz, sparkleChance, r, g, b, num2 * wispLook.HaloAlpha, look);
            }
        }
    }

    private void AddView(float[] view, double px, double py, double pz, float h, int color)
    {
        float x = (float)((double)view[0] * px + (double)view[4] * py + (double)view[8] * pz + (double)view[12]);
        float y = (float)((double)view[1] * px + (double)view[5] * py + (double)view[9] * pz + (double)view[13]);
        float z = (float)((double)view[2] * px + (double)view[6] * py + (double)view[10] * pz + (double)view[14]);
        AddRect(x, y, z, h, h, color);
    }

    private void DrawCores(float[] view)
    {
        for (int i = 0; i < coreCount; i++)
        {
            CoreDraw coreDraw = coreDraws[i];
            core.Draw(projection, view, coreDraw.X, coreDraw.Y, coreDraw.Z, coreDraw.Size, coreDraw.Spin, wispLook.CoreR, wispLook.CoreG, wispLook.CoreB, coreDraw.Alpha, look.CoreEdge);
        }
    }

    private double FlickerAlpha(int serial, double seconds, double depth)
    {
        return WatchfulnessForesightRules.FlickerAlpha(serial, seconds, depth, look.FlickerHzA, look.FlickerHzASpan, look.FlickerHzB, look.FlickerHzBSpan);
    }

    private void FlickerOffset(int serial, double seconds, double amplitude, out double dx, out double dy, out double dz)
    {
        WatchfulnessForesightRules.FlickerOffset(serial, seconds, amplitude, look.JitterHz, look.JitterHzSpan, out dx, out dy, out dz);
    }

    private void RainTint(int r, int g, int b, out int tr, out int tg, out int tb)
    {
        WatchfulnessForesightRules.RainTint(r, g, b, look.RainTint[0], look.RainTint[1], look.RainTint[2], look.RainTintMix, out tr, out tg, out tb);
    }

    internal TextCommandResult SpawnAmbient(int count)
    {
        RFMechanicsConfig settings = sync.Settings;
        if (failed)
        {
            return TextCommandResult.Error("Watchfulness renderer unavailable; check the client log.");
        }
        if (settings != null && settings.EnableElfWatchfulness && stance.Active)
        {
            EntityPlayer? entityPlayer = self;
            if (entityPlayer != null && entityPlayer.GetBehavior<PlayerRaceBehavior>()?.Race == PlayerRace.Elf && haveBody)
            {
                if (!settings.EnableElfAmbientWisps || Zooming)
                {
                    return TextCommandResult.Error("Ambient wisps are off or racial zoom is held.");
                }
                int value = SpawnInView(settings, count);
                return TextCommandResult.Success($"Spawned {value}/{count} ambient wisps 6-12 blocks ahead; {ambient.Count} live.");
            }
        }
        return TextCommandResult.Error("Enable elf Watchfulness first (Ctrl+H or your stance binding).");
    }

    private void OfferLight(int id, bool shines, double radius, double px, double py, double pz, double alpha, int r, int g, int b)
    {
        bool flag = lights.Forced >= 0;
        double scale = (flag ? 1.0 : (visuals.LightScale * lightDay));
        if (flag && !shines)
        {
            radius = 3.0;
        }
        double lightRange = ElfWispRules.LightIntensity(alpha, look.AmbientAlpha, radius, scale);
        lights.Offer(id, px * px + py * py + pz * pz, shines | flag, origin.X + px, origin.Y + py, origin.Z + pz, r, g, b, lightRange);
    }

    private int LightCap()
    {
        if (lights.Forced >= 0)
        {
            return lights.Forced;
        }
        RFMechanicsConfig settings = sync.Settings;
        if (settings != null)
        {
            return ElfWispRules.LightCount(WispYear(settings), settings.ElfWispLightCountSpring, settings.ElfWispLightCountSummer, settings.ElfWispLightCountAutumn, settings.ElfWispLightCountWinter);
        }
        return 0;
    }

    internal TextCommandResult ForceLights(int count)
    {
        if (lights.Failed)
        {
            return TextCommandResult.Error("Elf wisp lights unavailable; shining wisps brighten their halo instead. Check the client log.");
        }
        if (!Redesign)
        {
            return TextCommandResult.Error("Wisp lights need EnableElfWispRedesign.");
        }
        lights.Forced = ((count < 0) ? (-1) : Math.Min(count, lights.Capacity));
        return TextCommandResult.Success((lights.Forced < 0) ? "Wisp lights follow the shine roll and the day test again." : $"Forcing up to {lights.Forced} wisp lights on the nearest live wisps, ignoring the shine roll and daylight. .rfwisplight with no number ends it.");
    }

    internal TextCommandResult TestLight()
    {
        RFMechanicsConfig settings = sync.Settings;
        if (lights.Failed)
        {
            return TextCommandResult.Error("Elf wisp lights unavailable; shining wisps brighten their halo instead. Check the client log.");
        }
        if (failed)
        {
            return TextCommandResult.Error("Watchfulness renderer unavailable; check the client log.");
        }
        if (!Redesign)
        {
            return TextCommandResult.Error("Wisp lights need EnableElfWispRedesign.");
        }
        if (settings != null && settings.EnableElfWatchfulness && stance.Active)
        {
            EntityPlayer? entityPlayer = self;
            if (entityPlayer != null && entityPlayer.GetBehavior<PlayerRaceBehavior>()?.Race == PlayerRace.Elf && haveBody)
            {
                float[] cameraMatrixOriginf = api.Render.CameraMatrixOriginf;
                if (!WatchfulnessAmbientRules.ViewYaw(0f - cameraMatrixOriginf[2], 0f - cameraMatrixOriginf[10], out var yaw))
                {
                    return TextCommandResult.Error("Look less steeply up or down, then try again.");
                }
                double wx = body.X + Math.Sin(yaw) * 3.0;
                double wy = body.Y + self.LocalEyePos.Y;
                double wz = body.Z + Math.Cos(yaw) * 3.0;
                if (!lights.Test(wx, wy, wz, now))
                {
                    return TextCommandResult.Error("Elf wisp lights unavailable; shining wisps brighten their halo instead. Check the client log.");
                }
                return TextCommandResult.Success("Pure red test light (255, 0, 0) 3 blocks ahead at eye height for 10 s. If the world looks blue, the channel order is swapped.");
            }
        }
        return TextCommandResult.Error("Enable elf Watchfulness first (Ctrl+H or your stance binding).");
    }

    internal string Stats()
    {
        double num = 0.0;
        double num2 = 0.0;
        double num3 = 0.0;
        double num4 = 0.0;
        for (int i = 0; i < statCount; i++)
        {
            num += frameMs[i];
            num2 = Math.Max(num2, frameMs[i]);
            num3 += wispMs[i];
            num4 = Math.Max(num4, wispMs[i]);
        }
        int num5 = Math.Max(1, statCount);
        string value = (lights.Failed ? "unavailable" : $"{lights.Active}/{LightCap()}");
        return $"Elf wisps: cues {cues.Count}, ambient {ambient.Count} (target {ambientTarget}, anchors {anchors.Count}), glimpses {glimpses.Count}, lights: {value}. {JobStats()}. Frame ms over {statCount}: mean {num / (double)num5:0.00}, max {num2:0.00}. Wisp render CPU ms: mean {num3 / (double)num5:0.000}, max {num4:0.000}.";
    }
    public void Dispose()
    {
        api.Event.UnregisterRenderer(this, EnumRenderStage.AfterBlit);
        api.Event.ReloadShader -= LoadShader;
        Clear();
        meshRef?.Dispose();
        shader?.Dispose();
        shapes.Dispose();
        sign.Dispose();
        core.Dispose();
    }
}
