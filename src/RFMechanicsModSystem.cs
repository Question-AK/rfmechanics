using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Vintagestory.API.Datastructures;

namespace rfmechanics
{
    public class RFMechanicsModSystem : ModSystem
    {
        private const string HarmonyId = "rfmechanics";
        private Harmony? harmony;
        private static RFMechanicsConfig? config;
        private static ICoreAPI? staticApi;

        public static RFMechanicsConfig? Config => config;
        public static ICoreAPI? Api => staticApi;

        public override void Start(ICoreAPI api)
        {
            base.Start(api);
            staticApi = api;
            LoadConfig(api);
            api.Logger.Notification("[{0}] Build {1} ({2}{3})", Mod.Info.ModID, Mod.Info.Version, "700bbaad6e2f375d51c86b83342eeb86bf859c36", "");
            if (!api.ModLoader.IsModEnabled("raceframework"))
            {
                api.Logger.Notification("[{0}] raceframework not detected — race-trait mechanics ({1}, {2}, {3}, {4}) will never trigger; running in Mods-solo mode.", Mod.Info.ModID, config.DwarfTraitCode, config.ElfTraitCode, config.OrcTraitCode, config.GoblinTraitCode);
            }
            api.Logger.Notification("[rfmechanics] Config loaded. DwarfTraitCode={0}, EnableMiningCurve={1}, EnableOreCurve={2}, OreThreshold={3}, OreCeiling={4}, ClimbSpeedFactor={5}, ClimbSaturationPerSecond={6}, EnableClimbSpeed={7}, EnableClimbSaturation={8}, ElfTraitCode={9}, EnableBranchyLeavesPassthrough={10}, EnableTreeProximitySpeed={11}, TreeProximityRadius={12}, TreeProximityMaxBonus={13}, EnableTreeClimbing={14}, EnableFallDamageReduction={15}, FallDamageReductionFactor={16}, GoblinTraitCode={17}, EnableGoblinDarkvision={18}, GoblinDarkvisionStrength={19}, EnableGoblinFallDamageReduction={20}, GoblinFallDamageReductionFactor={21}", config.DwarfTraitCode, config.EnableMiningCurve, config.EnableOreCurve, config.OreThreshold, config.OreCeiling, config.ClimbSpeedFactor, config.ClimbSaturationPerSecond, config.EnableClimbSpeed, config.EnableClimbSaturation, config.ElfTraitCode, config.EnableBranchyLeavesPassthrough, config.EnableTreeProximitySpeed, config.TreeProximityRadius, config.TreeProximityMaxBonus, config.EnableTreeClimbing, config.EnableFallDamageReduction, config.FallDamageReductionFactor, config.GoblinTraitCode, config.EnableGoblinDarkvision, config.GoblinDarkvisionStrength, config.EnableGoblinFallDamageReduction, config.GoblinFallDamageReductionFactor);
            api.RegisterEntityBehaviorClass("rftreeproximity", typeof(RFTreeProximityBehavior));
            api.RegisterEntityBehaviorClass("rfelfidentity", typeof(PlayerRaceBehavior));
            api.RegisterEntityBehaviorClass("rfhalfgiantreach", typeof(HalfGiantReachBehavior));
            api.RegisterEntityBehaviorClass("rfstepheight", typeof(StepHeightBehavior));
            api.RegisterEntityBehaviorClass("rfelfzoom", typeof(RFElfZoomBehavior));
            api.RegisterEntityBehaviorClass("rfband", typeof(BandBehavior));
            api.RegisterEntityBehaviorClass("rfhalflingstate", typeof(HalflingStateBehavior));
            api.RegisterEntityBehaviorClass("rfburn", typeof(BurnBehavior));
            api.RegisterEntityBehaviorClass("rffrenzy", typeof(FrenzyBehavior));
            api.RegisterEntityBehaviorClass("rfgoblintunnel", typeof(RFGoblinTunnelBehavior));
            api.RegisterEntityBehaviorClass("rfgoblinscouting", typeof(RFGoblinScoutingBehavior));
            api.RegisterEntityBehaviorClass("rfgoblinrotaura", typeof(GoblinRotAuraBehavior));
            api.RegisterCropBehavior("RfGoblinCropStunt", typeof(GoblinCropStuntBehavior));
            api.RegisterItemClass("ItemCarriedAnimal", typeof(ItemCarriedAnimal));
            api.RegisterItemClass("ItemCarriedRock", typeof(ItemCarriedRock));
            api.RegisterEntity("EntityThrownRock", typeof(EntityThrownRock));
            api.RegisterBlockBehaviorClass("RfElfWoodHarvest", typeof(ElfWoodHarvestBehavior));
            harmony = new Harmony("rfmechanics");
            try
            {
                if (!Harmony.HasAnyPatches("rfmechanics"))
                {
                    PatchClassesOneByOne(api, harmony);
                }
                else
                {
                    api.Logger.Notification("[rfmechanics] Harmony patches already applied by another side's ModSystem instance, skipping.");
                }
            }
            catch (Exception ex)
            {
                api.Logger.Error("[rfmechanics] Harmony patch failed: {0}", ex);
            }
        }

        private static void PatchClassesOneByOne(ICoreAPI api, Harmony harmony)
        {
            List<string> list = new List<string>();
            List<string> list2 = new List<string>();
            int num = 0;
            int num2 = 0;
            Type[] typesFromAssembly = AccessTools.GetTypesFromAssembly(Assembly.GetExecutingAssembly());
            foreach (Type type in typesFromAssembly)
            {
                if (!type.HasHarmonyAttribute())
                {
                    continue;
                }
                num++;
                try
                {
                    List<MethodInfo> list3 = harmony.CreateClassProcessor(type).Patch();
                    if (list3 == null || !list3.Any((MethodInfo m) => m != null))
                    {
                        list.Add(type.FullName ?? type.Name);
                    }
                    else
                    {
                        num2++;
                    }
                }
                catch (Exception ex)
                {
                    list2.Add(type.FullName ?? type.Name);
                    api.Logger.Error("[rfmechanics] Harmony patch class {0} failed to patch {1}: {2}", type.FullName, DescribePatchTarget(type), ex);
                }
            }
            string text = $"[rfmechanics] Harmony: {num2} applied, {list.Count} skipped, {list2.Count} failed of {num} patch classes";
            if (list.Count > 0)
            {
                text = text + "; skipped: " + string.Join(", ", list);
            }
            if (list2.Count > 0)
            {
                text = text + "; failed: " + string.Join(", ", list2);
            }
            if (list2.Count == 0)
            {
                api.Logger.Notification("{0}", text);
            }
            else
            {
                api.Logger.Error("{0}", text);
            }
        }

        private static string DescribePatchTarget(Type patchClass)
        {
            try
            {
                HarmonyMethod harmonyMethod = HarmonyMethod.Merge(HarmonyMethodExtensions.GetFromType(patchClass));
                if (harmonyMethod.declaringType == null)
                {
                    return "TargetMethod()";
                }
                return harmonyMethod.declaringType.FullName + "." + (harmonyMethod.methodName ?? harmonyMethod.methodType?.ToString());
            }
            catch (Exception ex)
            {
                return "<unresolved target: " + ex.GetType().Name + ">";
            }
        }

        public override void StartClientSide(ICoreClientAPI api)
        {
            base.StartClientSide(api);
            RegisterFliesLagCommand(api);
        }

        /// <summary>Client-side fly tuning; distinct command name keeps server diagnostics reachable.</summary>
        private void RegisterFliesLagCommand(ICoreClientAPI api)
        {
            CommandArgumentParsers parsers = api.ChatCommands.Parsers;

            api.ChatCommands.Create("rfflieslag")
                .WithDescription("Live-tune world-space flies. Client-side only, not persisted.")
                .BeginSubCommand("sizeaura")
                    .WithDescription("Aura fly size in blocks (0.01-0.25, default 0.035).")
                    .WithArgs(parsers.OptionalFloat("blocks"))
                    .HandleWith(args => TuneFloat(args, "GoblinRotFliesSize", () => Config?.GoblinRotFliesSize, v => Config!.GoblinRotFliesSize = v))
                .EndSubCommand()
                .BeginSubCommand("speed")
                    .WithDescription("Independent fly drift in blocks/second (0-2, default 0.12).")
                    .WithArgs(parsers.OptionalFloat("speed"))
                    .HandleWith(args => TuneFloat(args, "GoblinRotFliesSpeed", () => Config?.GoblinRotFliesSpeed, v => Config!.GoblinRotFliesSpeed = v))
                .EndSubCommand()
                .BeginSubCommand("speedspit")
                    .WithDescription("Charge fly cruise speed (0.1-5 blocks/second, default 2.2), independent of aura flies.")
                    .WithArgs(parsers.OptionalFloat("speed"))
                    .HandleWith(args => TuneFloat(args, "GoblinSpitFliesSpeed", () => Config?.GoblinSpitFliesSpeed, v => Config!.GoblinSpitFliesSpeed = v))
                .EndSubCommand()
                .BeginSubCommand("trail")
                    .WithDescription("Retired following control; flies now stay in world space.")
                    .WithArgs(parsers.OptionalFloat("blocks"))
                    .HandleWith(args => TextCommandResult.Success("Aura flies stay in world space. Use .rfflieslag life to tune their lifetime. Charge flies use independent steering."))
                .EndSubCommand()
                .BeginSubCommand("aura")
                    .WithDescription("Retired following control; flies now stay in world space.")
                    .WithArgs(parsers.OptionalFloat("seconds"))
                    .HandleWith(args => TextCommandResult.Success("Aura flies stay in world space. Use .rfflieslag life to tune their lifetime. Charge flies use independent steering."))
                .EndSubCommand()
                .BeginSubCommand("life")
                    .WithDescription("Mean lifetime in seconds (0.5-5, default 2), with staggered fade in/out.")
                    .WithArgs(parsers.OptionalFloat("seconds"))
                    .HandleWith(args => TuneFloat(args, "GoblinRotFliesLifeSeconds", () => Config?.GoblinRotFliesLifeSeconds, v => Config!.GoblinRotFliesLifeSeconds = v))
                .EndSubCommand()
                .BeginSubCommand("opacitymin")
                    .WithDescription("Fly opacity at the smallest active aura (0-1, default 0.2).")
                    .WithArgs(parsers.OptionalFloat("opacity"))
                    .HandleWith(args => TuneFloat(args, "GoblinRotFliesOpacityMin", () => Config?.GoblinRotFliesOpacityMin, v => Config!.GoblinRotFliesOpacityMin = v))
                .EndSubCommand()
                .BeginSubCommand("opacitymax")
                    .WithDescription("Fly opacity at the largest aura (0-1, default 0.65).")
                    .WithArgs(parsers.OptionalFloat("opacity"))
                    .HandleWith(args => TuneFloat(args, "GoblinRotFliesOpacityMax", () => Config?.GoblinRotFliesOpacityMax, v => Config!.GoblinRotFliesOpacityMax = v))
                .EndSubCommand()
                .BeginSubCommand("size")
                    .WithDescription("Original winged charge-sprite width in blocks (0.01-0.25, default 0.06).")
                    .WithArgs(parsers.OptionalFloat("blocks"))
                    .HandleWith(args => TuneFloat(args, "GoblinSpitFliesSize", () => Config?.GoblinSpitFliesSize, v => Config!.GoblinSpitFliesSize = v))
                .EndSubCommand()
                .BeginSubCommand("radius")
                    .WithDescription("Get/set GoblinSpitFliesRadius (spit fly cloud horizontal radius, blocks).")
                    .WithArgs(parsers.OptionalFloat("blocks"))
                    .HandleWith(args => TuneFloat(args, "GoblinSpitFliesRadius", () => Config?.GoblinSpitFliesRadius, v => Config!.GoblinSpitFliesRadius = v))
                .EndSubCommand()
                .BeginSubCommand("vext")
                    .WithDescription("Get/set GoblinSpitFliesVerticalExtent (spit fly cloud vertical half-extent, blocks).")
                    .WithArgs(parsers.OptionalFloat("blocks"))
                    .HandleWith(args => TuneFloat(args, "GoblinSpitFliesVerticalExtent", () => Config?.GoblinSpitFliesVerticalExtent, v => Config!.GoblinSpitFliesVerticalExtent = v))
                .EndSubCommand();
        }

        /// <summary>Shared get/set body for /rfflieslag's tuning subcommands -- one implementation
        /// instead of four near-identical HandleWith blocks.</summary>
        private static TextCommandResult TuneFloat(TextCommandCallingArgs args, string fieldName, Func<double?> get, Action<double> set)
        {
            double? num = get();
            if (!num.HasValue)
            {
                return TextCommandResult.Success("Config not loaded.");
            }
            if (args.Parsers[0].IsMissing)
            {
                return TextCommandResult.Success($"{fieldName}={num.Value:F3}");
            }
            double num2 = (float)args[0];
            if (!double.IsFinite(num2) || num2 < 0.0)
            {
                return TextCommandResult.Error("Use a finite non-negative number.");
            }
            (double, double) tuple;
            switch (fieldName)
            {
            case "GoblinSpitFliesSize":
            case "GoblinRotFliesSize":
                tuple = (0.01, 0.25);
                break;
            case "GoblinRotFliesSpeed":
                tuple = (0.0, 2.0);
                break;
            case "GoblinSpitFliesSpeed":
                tuple = (0.1, 5.0);
                break;
            case "GoblinRotFliesLifeSeconds":
                tuple = (0.5, 5.0);
                break;
            case "GoblinRotFliesOpacityMax":
            case "GoblinRotFliesOpacityMin":
                tuple = (0.0, 1.0);
                break;
            case "GoblinSpitFliesRadius":
                tuple = (0.4, 2.0);
                break;
            case "GoblinSpitFliesVerticalExtent":
                tuple = (0.1, 1.0);
                break;
            default:
                tuple = (0.0, 5.0);
                break;
            }
            var (num3, num4) = tuple;
            if (num2 < num3 - 1E-06 || num2 > num4 + 1E-06)
            {
                return TextCommandResult.Error($"Use a value between {num3} and {num4}.");
            }
            num2 = Math.Clamp(num2, num3, num4);
            set(num2);
            return TextCommandResult.Success($"{fieldName} set to {num2:F3} (this session only, not saved to rfmechanics.json)");
        }

        public override void Dispose()
        {
            if (harmony != null)
            {
                harmony.UnpatchAll("rfmechanics");
                harmony = null;
            }
            RFElfZoomBehavior.ResetStaticState();
            GoblinRotAuraRegistry.ClearAll();
            GoblinReveal.ClearAll();
            base.Dispose();
        }

        /// <summary>Missing file or successful parse are stored back (this drops stale/removed
        /// keys and adds new ones). Malformed JSON falls back to defaults in memory only,
        /// without touching the file, so the user's broken JSON is left in place to fix.</summary>
        private static void LoadConfig(ICoreAPI api)
        {
            bool flag = false;
            RFMechanicsConfig rFMechanicsConfig;
            try
            {
                rFMechanicsConfig = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json");
            }
            catch (Exception ex)
            {
                api.Logger.Error("[rfmechanics] Failed to parse rfmechanics.json, using defaults without overwriting the file: {0}", ex);
                rFMechanicsConfig = null;
                flag = true;
            }
            config = rFMechanicsConfig ?? new RFMechanicsConfig();
            if (config.MigrateGoblinAura())
            {
                api.Logger.Notification("[rfmechanics] Migrated goblin aura revision 4: rot-fly size {0}/speed {1}, spit-fly size {2}/radius {3}/retarget {4}s, aura radius max {5}.", config.GoblinRotFliesSize, config.GoblinRotFliesSpeed, config.GoblinSpitFliesSize, config.GoblinSpitFliesRadius, config.GoblinSpitFliesRetargetSeconds, config.GoblinRotAuraRadiusMax);
            }
            if (config.MigrateSmellVisuals())
            {
                api.Logger.Notification("[rfmechanics] Migrated smell visuals to revision 2: walking/full focus, acquisition 4.5-13.5s, stronger body-size contrast, yellow-green fallback.");
            }
            if (config.MigrateStepHeight())
            {
                api.Logger.Notification("[rfmechanics] Step height revision 2: baseline StepHeightValue={0} for every race, ElfStepHeightOverride={1} for elves. The per-player elf toggle and /rfelfstepheight stay retired.", config.StepHeightValue, config.ElfStepHeightOverride);
            }
            if (config.MigrateGoblinClimb())
            {
                api.Logger.Notification("[rfmechanics] Goblin climb revision 2: repaired rock-climb prefixes that matched no block (mossystonebricks-, lichenstonebricks-, peatbrick, refractorybricks).");
            }
            if (config.MigrateHalfGiantAnimalCarry())
            {
                api.Logger.Notification("[rfmechanics] Half-Giant animal carry revision 2: reach {0}, size reference {1}; tag-exempt prefixes [{2}] at reach {3}.", config.HalfGiantAnimalCarryReach, config.HalfGiantAnimalCarryReferenceEntityCode, string.Join(", ", config.HalfGiantAnimalCarryTagExemptCodePathPrefixes ?? Array.Empty<string>()), config.HalfGiantAnimalCarryTagExemptReach);
            }
            if (config.MigrateHalfGiantThrowTuning())
            {
                api.Logger.Notification("[rfmechanics] Half-Giant throw tuning revision 1: full charge {0}s, power multiplier {1}x, set-down guard {2}ms.", config.HalfGiantThrowFullChargeSeconds, config.HalfGiantThrowFullChargeSpeedMultiplier, config.HalfGiantAnimalCarryReleaseGuardMilliseconds);
            }
            if (config.MigrateHalfGiantWading())
            {
                api.Logger.Notification("[rfmechanics] Half-Giant wading revision 1: wading speed factor {0}x.", config.HalfGiantWadingSpeedFactor);
            }
            if (config.MigrateFrogWading())
            {
                api.Logger.Notification("[rfmechanics] Frog wading revision 2: wading speed factor {0}x, swim line {1} above feet.", config.FrogWadingSpeedFactor, config.FrogSwimLineAboveFeet);
            }
            if (config.MigrateBandSizes())
            {
                api.Logger.Notification("[rfmechanics] Band sizes revision 1: Lean target size {0}.", config.BandSizes.Lean);
            }
            if (config.MigrateOrcTuning())
            {
                api.Logger.Notification("[rfmechanics] Orc tuning revision 1: FrenzySatietyGate {0}, BurnProteinPerHp {1}, BurnHealthFracStart {2}.", config.FrenzySatietyGate, config.BurnProteinPerHp, config.BurnHealthFracStart);
            }
            if (config.MigrateChunkScar())
            {
                api.Logger.Notification("[rfmechanics] Migrated chunk scar revision 1: tracking writes off by default; saved counters untouched.");
            }
            if (config.MigrateGoblinAlwaysDetect())
            {
                api.Logger.Notification("[rfmechanics] Goblin scouting revision 1: always-detect range {0} blocks (replaces GoblinScoutingContactRevealRange).", config.GoblinAlwaysDetectBlocks);
            }
            if (config.MigrateGoblinStealth())
            {
                api.Logger.Notification("[rfmechanics] Goblin stealth revision 3: dark ranges crouched {0}/sprinting {1} blocks, reveal {2}s, sneak speed bonus {3}, darkness speed bonus {4}, rot family [{5}].", config.GoblinDarkRangeCrouched, config.GoblinDarkRangeSprinting, config.GoblinRevealSeconds, config.GoblinScoutingSneakSpeedBonus, config.GoblinScoutingDarknessWalkSpeedBonus, string.Join(", ", config.GoblinScoutingDrifterFamilyCodes ?? Array.Empty<string>()));
            }
            if (config.MigrateGoblinBuild2())
            {
                api.Logger.Notification("[rfmechanics] Goblin build 2 revision 1: skitter {0}s, scatter {1}s, drop strike window {2}s, sun sizzle volume {3}.", config.GoblinSkitterSeconds, config.GoblinScatterSeconds, config.GoblinDropStrikeWindowSeconds, config.GoblinSunSizzleVolume);
            }
            if (config.MigrateGoblinPanStart())
            {
                api.Logger.Notification("[rfmechanics] Goblin PAN start revision 1: RaceStartLevels has {0} rows; Goblin PAN 5 added unless a Goblin PAN row was already there.", config.RaceStartLevels?.Length ?? 0);
            }
            if (config.MigrateGoblinBuild3())
            {
                api.Logger.Notification("[rfmechanics] Goblin build 3 revision 1: sun sizzle volume {0}, scavenger range {1}, coat drip colour {2}, rate {3}/s, life {4}s.", config.GoblinSunSizzleVolume, config.GoblinScavengerRange, config.GoblinCoatDripColor, config.GoblinCoatDripRate, config.GoblinCoatDripLifeSeconds);
            }
            if (config.MigrateGoblinBuild4())
            {
                api.Logger.Notification("[rfmechanics] Goblin build 4 revision 1: rot fly size {0}, sneak speed bonus {1}.", config.GoblinRotFliesSize, config.GoblinScoutingSneakSpeedBonus);
            }
            if (config.MigrateOrcBuild1())
            {
                api.Logger.Notification("[rfmechanics] Orc build 1 revision 1: band sizes, hunger rates, Lean max health and Bulky ranged accuracy moved to the new defaults where they were still at the old ones.");
            }
            if (config.MigrateGoblinBuild6())
            {
                api.Logger.Notification("[rfmechanics] Goblin build 6 revision 1: night buzz range {0} blocks.", config.GoblinNightBuzzRange);
            }
            if (config.MigrateOrcBuild2())
            {
                api.Logger.Notification("[rfmechanics] Orc build 2 revision 1: breath sound {0}, stomach growl sound {1}, Blooded haze density {2}.", config.OrcFrenzyBreathSound, config.OrcStomachGrowlSound, config.HazeBloodedDensity);
            }
            if (config.MigrateOrcBuild2Fix())
            {
                api.Logger.Notification("[rfmechanics] Orc build 2 fix revision 1: shared carcass seconds {0}, Da Biggest prey volume {1}, Standard Rend volume {2}.", config.OrcSharedCarcassSeconds, config.OrcBiggestPreyMinVolume, config.RendStandardMaxVolume);
            }
            if (config.MigrateOrcDev10Fix())
            {
                api.Logger.Notification("[rfmechanics] Orc dev.10 fix revision 1: Da Biggest prey volume {0}, prey codes {1}.", config.OrcBiggestPreyMinVolume, string.Join(", ", config.OrcBiggestPreyCodes ?? Array.Empty<string>()));
            }
            if (!flag)
            {
                api.StoreModConfig(config, "rfmechanics.json");
            }
        }

        public static double ComputeDepthFrac(IBlockAccessor accessor, BlockPos pos)
        {
            int terrainMapheightAt = accessor.GetTerrainMapheightAt(pos);
            if (terrainMapheightAt <= 0)
            {
                return 0.0;
            }
            return DwarfStonebraceRules.SurfaceDepthFraction(pos.Y, terrainMapheightAt, config.DwarfStonebraceFullDepthBlocks);
        }

        public static double ComputeAltitudeFrac(int y, int seaLevel)
        {
            if (seaLevel <= 0)
            {
                return 0.0;
            }
            return GameMath.Clamp((double)(y - seaLevel) / (double)seaLevel, 0.0, 1.0);
        }

        public static double ComputeBonus(double depthFrac, int y, int seaLevel)
        {
            return Math.Min(depthFrac * config.MiningDepthWeight + ComputeAltitudeFrac(y, seaLevel) * config.MiningAltitudeWeight, config.MiningBonusCap);
        }

        public static double ComputeOreBonus(double depthFrac)
        {
            double oreThreshold = config.OreThreshold;
            if (oreThreshold >= 1.0)
            {
                return 0.0;
            }
            if (depthFrac <= oreThreshold)
            {
                return 0.0;
            }
            return config.OreCeiling * (depthFrac - oreThreshold) / (1.0 - oreThreshold);
        }

        // ── Command registration ──

        public override void StartServerSide(ICoreServerAPI api)
        {
            base.StartServerSide(api);
            RegisterDwarfDepthCommand(api);
            RegisterStatsFixCommand(api);
            if (Mod.Info.Version.Contains("-dev"))
            {
                RegisterPhase0Commands(api);
            }
            RegisterBandCommand(api);
            RegisterRotAuraDiagCommand(api);
            RegisterRotAuraDebugCommand(api);
            RegisterChunkScarCommand(api);
            RegisterFliesDiagCommand(api);
            api.Event.ServerRunPhase(EnumServerRunPhase.GameReady, () =>
            {
                WarnUnknownTraitCodes(api);
            });
        }

        private static void WarnUnknownTraitCodes(ICoreServerAPI api)
        {
            RFMechanicsConfig rFMechanicsConfig = Config;
            if (rFMechanicsConfig == null || !api.ModLoader.IsModEnabled("raceframework"))
            {
                return;
            }
            CharacterSystem modSystem = api.ModLoader.GetModSystem<CharacterSystem>();
            if (modSystem == null)
            {
                return;
            }
            HashSet<string> hashSet = new HashSet<string>(modSystem.TraitsByCode.Keys, StringComparer.Ordinal);
            foreach (CharacterClass characterClass in modSystem.characterClasses)
            {
                if (characterClass?.Traits != null)
                {
                    string[] traits = characterClass.Traits;
                    foreach (string item in traits)
                    {
                        hashSet.Add(item);
                    }
                }
            }
            if (hashSet.Count == 0)
            {
                return;
            }
            (string, string)[] array = new (string, string)[9]
            {
                ("DwarfTraitCode", rFMechanicsConfig.DwarfTraitCode),
                ("ElfTraitCode", rFMechanicsConfig.ElfTraitCode),
                ("OrcTraitCode", rFMechanicsConfig.OrcTraitCode),
                ("GoblinTraitCode", rFMechanicsConfig.GoblinTraitCode),
                ("HalfGiantTraitCode", rFMechanicsConfig.HalfGiantTraitCode),
                ("FrogTraitCode", rFMechanicsConfig.FrogTraitCode),
                ("GnomeTraitCode", rFMechanicsConfig.GnomeTraitCode),
                ("HalflingTraitCode", rFMechanicsConfig.HalflingTraitCode),
                ("rfdiag", "rf-dwarf-negative")
            };
            for (int i = 0; i < array.Length; i++)
            {
                var (text, text2) = array[i];
                if (!string.IsNullOrEmpty(text2) && !hashSet.Contains(text2))
                {
                    api.Logger.Warning("[rfmechanics] {0} '{1}' is not a loaded trait code", text, text2);
                }
            }
        }

        /// <summary>Chunk scar tracker commands (RFMechanicsConfig.
        /// ChunkScarTrackingEnabled, ChunkScarTracker, ChunkScarBreakPatch) -- archived passive
        /// data collector, see ChunkScarTracker.cs's header. "here"/"around"/
        /// "bench"/"rate" only read; "selftest" writes then immediately removes its own
        /// dedicated key, net no persisted change. "reset" is the only subcommand that leaves
        /// persisted state mutated, so it alone is bumped to root privilege, overriding the
        /// parent's chat-level default -- same shape as /rfphase0's per-command root gate but
        /// scoped to just one subcommand here since the rest are effectively read-only.</summary>
        private void RegisterChunkScarCommand(ICoreServerAPI api)
        {
            api.ChatCommands.Create("rfscar")
                .WithDescription("Diagnostic-only chunk scar tracker (no gameplay effect) -- IMapChunk moddata persistence and read-cost checks.")
                .RequiresPrivilege(Privilege.chat)
                .BeginSubCommand("here")
                    .WithDescription("Print scar and leaf counts (raw, decayed, hours since last write) for the calling player's current map chunk.")
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        var cfg = Config;
                        if (cfg == null)
                            return TextCommandResult.Success("Config not loaded.");

                        var pos = player.Entity.Pos.AsBlockPos;
                        int cx = ChunkScarTracker.ToChunkCoord(pos.X);
                        int cz = ChunkScarTracker.ToChunkCoord(pos.Z);
                        double nowHours = player.Entity.World.Calendar.TotalHours;
                        var ba = api.World.BlockAccessor;

                        string FormatOne(string label, string key)
                        {
                            var status = ChunkScarTracker.TryGetRaw(ba, cx, cz, key, out ChunkScarData? data);
                            if (status == ChunkScarCellStatus.Unloaded)
                                return string.Format("{0}: map chunk not resident", label);
                            if (status == ChunkScarCellStatus.AbsentKey)
                                return string.Format("{0}: never recorded", label);

                            int decayed = ChunkScarTracker.ComputeDecayed(data!, nowHours, cfg.ChunkScarDecayHoursPerPoint);
                            double sinceHours = Math.Max(0.0, nowHours - data!.LastWriteHours);
                            return string.Format("{0}: raw={1} decayed={2} hoursSinceLastWrite={3:F2}", label, data.Count, decayed, sinceHours);
                        }

                        string msg = string.Format("mapChunk=({0},{1})\n{2}\n{3}",
                            cx, cz, FormatOne("scar", ChunkScarTracker.ScarKey), FormatOne("leaf", ChunkScarTracker.LeafScarKey));
                        return TextCommandResult.Success(msg);
                    })
                .EndSubCommand()
                .BeginSubCommand("around")
                    .WithDescription("Print a grid of decayed scar values for the calling player's current map chunk and its neighbours (radius from ChunkScarNeighborSampleRadius).")
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        var cfg = Config;
                        if (cfg == null)
                            return TextCommandResult.Success("Config not loaded.");

                        var pos = player.Entity.Pos.AsBlockPos;
                        int cx = ChunkScarTracker.ToChunkCoord(pos.X);
                        int cz = ChunkScarTracker.ToChunkCoord(pos.Z);
                        double nowHours = player.Entity.World.Calendar.TotalHours;
                        int radius = cfg.ChunkScarNeighborSampleRadius;
                        var ba = api.World.BlockAccessor;

                        ChunkScarSample[,] grid = ChunkScarTracker.SampleGrid(ba, cx, cz, radius, nowHours, cfg.ChunkScarDecayHoursPerPoint, ChunkScarTracker.ScarKey);

                        var sb = new System.Text.StringBuilder();
                        sb.AppendFormat("Decayed scar grid, mapChunk=({0},{1}) radius={2} (U=unloaded, .=never recorded):\n", cx, cz, radius);
                        for (int dz = -radius; dz <= radius; dz++)
                        {
                            var rowParts = new string[radius * 2 + 1];
                            for (int dx = -radius; dx <= radius; dx++)
                            {
                                ChunkScarSample sample = grid[dx + radius, dz + radius];
                                rowParts[dx + radius] = sample.Status switch
                                {
                                    ChunkScarCellStatus.Unloaded => "U",
                                    ChunkScarCellStatus.AbsentKey => ".",
                                    _ => sample.DecayedCount.ToString()
                                };
                            }
                            sb.AppendLine(string.Join(" ", rowParts));
                        }

                        return TextCommandResult.Success(sb.ToString());
                    })
                .EndSubCommand()
                .BeginSubCommand("bench")
                    .WithDescription("Run the neighbour-grid read 1000 times and report total/mean cost, plus how many sampled cells were unloaded (a cheap read that would make the timing look artificially fast).")
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        var cfg = Config;
                        if (cfg == null)
                            return TextCommandResult.Success("Config not loaded.");

                        var pos = player.Entity.Pos.AsBlockPos;
                        int cx = ChunkScarTracker.ToChunkCoord(pos.X);
                        int cz = ChunkScarTracker.ToChunkCoord(pos.Z);
                        double nowHours = player.Entity.World.Calendar.TotalHours;
                        int radius = cfg.ChunkScarNeighborSampleRadius;
                        var ba = api.World.BlockAccessor;

                        const int iterations = 1000;

                        // Warmup excluded from the timed loop -- first-touch cost, not steady-state read cost.
                        ChunkScarTracker.SampleGrid(ba, cx, cz, radius, nowHours, cfg.ChunkScarDecayHoursPerPoint, ChunkScarTracker.ScarKey);

                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        for (int i = 0; i < iterations; i++)
                        {
                            ChunkScarTracker.SampleGrid(ba, cx, cz, radius, nowHours, cfg.ChunkScarDecayHoursPerPoint, ChunkScarTracker.ScarKey);
                        }
                        sw.Stop();

                        double totalMs = sw.Elapsed.TotalMilliseconds;
                        double meanMicrosPerRead = sw.Elapsed.TotalMicroseconds / iterations;

                        // Counted once, untimed, after the loop -- chunk residency doesn't change
                        // within a millisecond-scale benchmark, and counting per-iteration would
                        // pollute the very number being measured.
                        ChunkScarSample[,] sampleGrid = ChunkScarTracker.SampleGrid(ba, cx, cz, radius, nowHours, cfg.ChunkScarDecayHoursPerPoint, ChunkScarTracker.ScarKey);
                        int unloadedCells = 0;
                        int totalCells = 0;
                        foreach (ChunkScarSample sample in sampleGrid)
                        {
                            totalCells++;
                            if (sample.Status == ChunkScarCellStatus.Unloaded) unloadedCells++;
                        }

                        int gridSide = radius * 2 + 1;
                        return TextCommandResult.Success(string.Format(
                            "{0}x{0} neighbour read x{1}: totalMs={2:F3} meanMicrosPerRead={3:F3} unloadedCells={4}/{5} (unloaded reads are cheap -- a fast mean with many unloaded cells is not a real perf number)",
                            gridSide, iterations, totalMs, meanMicrosPerRead, unloadedCells, totalCells));
                    })
                .EndSubCommand()
                .BeginSubCommand("reset")
                    .WithDescription("Clear the scar and leaf counters for the calling player's current map chunk.")
                    .RequiresPrivilege(Privilege.root)
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        var pos = player.Entity.Pos.AsBlockPos;
                        int cx = ChunkScarTracker.ToChunkCoord(pos.X);
                        int cz = ChunkScarTracker.ToChunkCoord(pos.Z);
                        var ba = api.World.BlockAccessor;

                        ChunkScarTracker.Reset(ba, cx, cz, ChunkScarTracker.ScarKey);
                        ChunkScarTracker.Reset(ba, cx, cz, ChunkScarTracker.LeafScarKey);

                        return TextCommandResult.Success(string.Format("Cleared scar and leaf counters for mapChunk=({0},{1}).", cx, cz));
                    })
                .EndSubCommand()
                .BeginSubCommand("rate")
                    .WithDescription("Print raw count, first/most-recent break hour, and elapsed hours between them, separately for scar and leaf, for the calling player's current map chunk.")
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        var pos = player.Entity.Pos.AsBlockPos;
                        int cx = ChunkScarTracker.ToChunkCoord(pos.X);
                        int cz = ChunkScarTracker.ToChunkCoord(pos.Z);
                        var ba = api.World.BlockAccessor;

                        string FormatRate(string label, string key)
                        {
                            var status = ChunkScarTracker.TryGetRaw(ba, cx, cz, key, out ChunkScarData? data);
                            if (status == ChunkScarCellStatus.Unloaded)
                                return string.Format("{0}: map chunk not resident", label);
                            if (status == ChunkScarCellStatus.AbsentKey)
                                return string.Format("{0}: never recorded", label);

                            double elapsed = Math.Max(0.0, data!.LastWriteHours - data.FirstWriteHours);
                            return string.Format("{0}: count={1} firstBreakHour={2:F2} lastBreakHour={3:F2} elapsedHours={4:F2}",
                                label, data.Count, data.FirstWriteHours, data.LastWriteHours, elapsed);
                        }

                        string msg = string.Format("mapChunk=({0},{1})\n{2}\n{3}",
                            cx, cz, FormatRate("scar", ChunkScarTracker.ScarKey), FormatRate("leaf", ChunkScarTracker.LeafScarKey));
                        return TextCommandResult.Success(msg);
                    })
                .EndSubCommand()
                .BeginSubCommand("selftest")
                    .WithDescription("Round-trip a sentinel through SetModdata/GetModdata on the current map chunk, and report this mod's own prefix/postfix count on Block.OnBlockBroken (expected 1/1 -- more means the PatchAll double-patch bug is back).")
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        var pos = player.Entity.Pos.AsBlockPos;
                        bool roundTripOk = ChunkScarTracker.SelfTest(api.World, pos, out int byteLength);

                        ChunkScarBreakPatch.CountOwnPatches(HarmonyId, out int prefixCount, out int postfixCount);
                        string patchWarning = (prefixCount != 1 || postfixCount != 1)
                            ? " WARNING: expected 1 prefix/1 postfix -- double-patch bug may be back, every scar count this session is suspect."
                            : "";

                        return TextCommandResult.Success(string.Format(
                            "selftest: roundTrip={0} payloadBytes={1} | OnBlockBroken patches owned by rfmechanics: prefixes={2} postfixes={3}{4}",
                            roundTripOk ? "PASS" : "FAIL", byteLength, prefixCount, postfixCount, patchWarning));
                    })
                .EndSubCommand();
        }

        /// <summary>Read the server aura state and calendar-day recovery for the caller.</summary>
        private void RegisterRotAuraDiagCommand(ICoreServerAPI api)
        {
            api.ChatCommands.Create("rfrotdiag")
                .WithDescription("Show literal-rot aura radius, recovery and fly targets for the calling player.")
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(args => Config == null ? TextCommandResult.Error("Config not loaded.")
                    : TextCommandResult.Success(GoblinAuraCommands.Describe(args.Caller.Player, Config)));
        }

        /// <summary>Report aura and charge targets; the renderer may cull flies near the camera.</summary>
        private void RegisterFliesDiagCommand(ICoreServerAPI api)
        {
            api.ChatCommands.Create("rfflies")
                .WithDescription("Show literal-rot aura radius, recovery and fly targets for the calling player.")
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(args => Config == null ? TextCommandResult.Error("Config not loaded.")
                    : TextCommandResult.Success(GoblinAuraCommands.Describe(args.Caller.Player, Config)));
        }

        /// <summary>Register radius, off, age, registry and legacy world-timescale test commands.</summary>
        private void RegisterRotAuraDebugCommand(ICoreServerAPI api)
        {
            GoblinAuraCommands.Register(api);
        }

        /// <summary>Registered server-side only: EntityBehaviorHunger and entity.Attributes
        /// (rf-climbseconds/rf-climbflush) are server-authoritative, not synced to the client, so
        /// reading them from a client-side registration would silently return null/default.</summary>
        private void RegisterDwarfDepthCommand(ICoreAPI api)
        {
            api.ChatCommands.Create("dwarfdepth").WithDescription("Print depth/altitude curve debug info for the calling player").RequiresPrivilege(Privilege.chat)
                .HandleWith((TextCommandCallingArgs args) =>
                {
                    IPlayer player = args.Caller.Player;
                    if (player == null)
                    {
                        return TextCommandResult.Success("No player context.");
                    }
                    BlockPos asBlockPos = player.Entity.Pos.AsBlockPos;
                    int y = asBlockPos.Y;
                    int seaLevel = api.World.SeaLevel;
                    int terrainMapheightAt = api.World.BlockAccessor.GetTerrainMapheightAt(asBlockPos);
                    bool flag = player.Entity.WatchedAttributes.GetString("characterClass") != null;
                    bool flag2 = RaceTraits.HasTrait(player, config.DwarfTraitCode);
                    double num = ComputeDepthFrac(api.World.BlockAccessor, asBlockPos);
                    double num2 = ComputeAltitudeFrac(y, seaLevel);
                    double num3 = ComputeBonus(num, y, seaLevel);
                    double num4 = 1.0 + num3;
                    InlineArray10<object> buffer = default;
                    buffer[0] = y;
                    buffer[1] = terrainMapheightAt;
                    buffer[2] = seaLevel;
                    buffer[3] = num;
                    buffer[4] = num2;
                    buffer[5] = num3;
                    buffer[6] = num4;
                    buffer[7] = flag;
                    buffer[8] = flag2;
                    buffer[9] = config.DwarfTraitCode;
                    return TextCommandResult.Success(string.Format("Y={0} SurfaceY={1} SeaLevel={2} depthFrac={3:F4} altFrac={4:F4} bonus={5:F4} multiplier={6:F4} hasClass={7} traitDetected={8} traitCode={9}", (ReadOnlySpan<object?>)buffer));
                });
            api.ChatCommands.Create("rfdiag").WithDescription("Dump raw traits and blended stats for the calling player (diagnostic)").RequiresPrivilege(Privilege.chat)
                .HandleWith((TextCommandCallingArgs args) =>
                {
                    IPlayer player = args.Caller.Player;
                    if (player == null)
                    {
                        return TextCommandResult.Success("No player context.");
                    }
                    SyncedTreeAttribute watchedAttributes = player.Entity.WatchedAttributes;
                    string[] stringArray = watchedAttributes.GetStringArray("extraTraits");
                    string text = ((stringArray == null) ? "(null)" : string.Join(",", stringArray));
                    float blended = player.Entity.Stats.GetBlended("walkspeed");
                    float blended2 = player.Entity.Stats.GetBlended("hungerrate");
                    CharacterSystem modSystem = api.ModLoader.GetModSystem<CharacterSystem>();
                    bool flag = !string.IsNullOrEmpty(watchedAttributes.GetString("characterClass"));
                    bool flag2 = flag && modSystem != null && modSystem.HasTrait(player, "rf-dwarf-positive");
                    bool flag3 = flag && modSystem != null && modSystem.HasTrait(player, "rf-dwarf-negative");
                    bool flag4 = flag && modSystem != null && modSystem.HasTrait(player, "dwarf-negative");
                    bool flag5 = flag && modSystem != null && modSystem.HasTrait(player, config.ElfTraitCode);
                    float num = player.Entity.Attributes.GetFloat("rf-climbseconds");
                    float num2 = player.Entity.Attributes.GetFloat("rf-climbflush");
                    EntityBehaviorHunger behavior = player.Entity.GetBehavior<EntityBehaviorHunger>();
                    string text2 = ((behavior == null) ? "(no hunger behavior)" : $"{behavior.Saturation:F1}/{behavior.MaxSaturation:F1}");
                    PlayerRace playerRace = player.Entity.GetBehavior<PlayerRaceBehavior>()?.Race ?? PlayerRace.None;
                    InlineArray12<object> buffer = default;
                    buffer[0] = playerRace;
                    buffer[1] = text;
                    buffer[2] = blended;
                    buffer[3] = blended2;
                    buffer[4] = flag2;
                    buffer[5] = flag3;
                    buffer[6] = flag4;
                    buffer[7] = config.ElfTraitCode;
                    buffer[8] = flag5;
                    buffer[9] = num;
                    buffer[10] = num2;
                    buffer[11] = text2;
                    string text3 = string.Format("Race={0} extraTraits=[{1}] walkspeed={2:F4} hungerrate={3:F4} rf-dwarf-positive={4} rf-dwarf-negative={5} dwarf-negative={6} {7}={8} bankedClimbSeconds={9:F2} flushTimer={10:F2} saturation={11}", (ReadOnlySpan<object?>)buffer);
                    return TextCommandResult.Success(text3 + "\n" + FormatStatBreakdown(player, "miningSpeedMul") + "\n" + FormatStatBreakdown(player, "forageDropRate") + "\n" + FormatStatBreakdown(player, "wildCropDropRate") + "\n" + FormatStatBreakdown(player, "hungerrate") + "\n" + FormatStatBreakdown(player, "walkspeed"));
                });
        }

        /// <summary>LANDMINE: a bare "&gt;" in chat-command output desyncs the client's rich-text
        /// tag parser, silently failing to display the whole message even though it's written to
        /// client-chat.log correctly -- avoid any bare "&lt;"/"&gt;" here (e.g. no literal "-&gt;").</summary>
        private static string FormatStatBreakdown(IPlayer player, string category)
        {
            try
            {
                var floatStats = player.Entity.Stats[category];
                var parts = new System.Collections.Generic.List<string>();
                foreach (var kv in floatStats.ValuesByKey)
                    parts.Add(string.Format("{0}={1:F3}", kv.Key, kv.Value.Value));

                return string.Format("{0}: {1}, blended={2:F3}", category, string.Join(" ", parts), player.Entity.Stats.GetBlended(category));
            }
            catch (Exception ex)
            {
                return string.Format("{0}: (unavailable: {1})", category, ex.Message);
            }
        }

        /// <summary>Workaround for a race/model-swap bug external to rfmechanics: whatever
        /// performs a live model swap (e.g. PlayerModelLib) updates characterClass/extraTraits
        /// but never re-invokes CharacterSystem.applyTraitAttributes, leaving old trait-sourced
        /// Stats entries stuck at the previous race's values. setCharacterClass(...,
        /// initializeGear: false) re-runs that recompute without touching gear.</summary>
        private void RegisterStatsFixCommand(ICoreServerAPI api)
        {
            api.ChatCommands.Create("rfstatsfix")
                .WithDescription("Force a full trait/stat recompute for the calling player (fixes stale walkspeed/hungerrate left over from a race/model swap)")
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(args =>
                {
                    IPlayer player = args.Caller.Player;
                    if (player == null)
                        return TextCommandResult.Success("No player context.");

                    string classCode = player.Entity.WatchedAttributes.GetString("characterClass");
                    if (string.IsNullOrEmpty(classCode))
                        return TextCommandResult.Success("No characterClass set; nothing to refresh.");

                    var charSys = api.ModLoader.GetModSystem<CharacterSystem>();
                    if (charSys == null)
                        return TextCommandResult.Success("CharacterSystem not found.");

                    charSys.setCharacterClass(player.Entity, classCode, false);
                    return TextCommandResult.Success("Recomputed trait/stat attributes for class '" + classCode + "'.");
                });
        }

        private void RegisterBandCommand(ICoreServerAPI api)
        {
            CommandArgumentParsers parsers = api.ChatCommands.Parsers;
            api.ChatCommands.Create("rfband").WithDescription("Orc band diagnostics: band, protein fraction, size readout, and a root-only override.").RequiresPrivilege(Privilege.root)
                .BeginSubCommand("dump")
                .WithDescription("Dump band, protein fraction, size and rf-orc-state for the calling player, or a named online player.")
                .WithArgs(parsers.OptionalWord("player"))
                .HandleWith((TextCommandCallingArgs args) =>
                {
                    IPlayer player = ResolveTargetPlayer(api, args, (string)args[0]);
                    if (player == null)
                    {
                        return TextCommandResult.Error("No such player online.");
                    }
                    RFMechanicsConfig rFMechanicsConfig = Config;
                    if (rFMechanicsConfig == null)
                    {
                        return TextCommandResult.Success("Config not loaded.");
                    }
                    Entity entity = player.Entity;
                    bool flag = RaceTraits.HasTrait(player, rFMechanicsConfig.OrcTraitCode);
                    BandBehavior behavior = entity.GetBehavior<BandBehavior>();
                    float num = entity.WatchedAttributes.GetFloat("entitySize", 1f);
                    string text;
                    if (behavior == null)
                    {
                        text = "(no band behavior)";
                    }
                    else
                    {
                        InlineArray5<object> buffer = default;
                        buffer[0] = behavior.CurrentBand;
                        buffer[1] = (int)behavior.CurrentBand;
                        buffer[2] = entity.Attributes.GetBool("rf-orc-band-active");
                        buffer[3] = num;
                        buffer[4] = behavior.TargetSize;
                        text = string.Format("band={0} ({1}) bandActive={2} entitySize={3:F3} targetSize={4:F3}", (ReadOnlySpan<object?>)buffer);
                    }
                    string text2 = text;
                    EntityBehaviorHunger behavior2 = entity.GetBehavior<EntityBehaviorHunger>();
                    string text3 = ((behavior2 == null) ? "(no hunger behavior)" : $"proteinFrac={((behavior2.MaxSaturation > 0f) ? (behavior2.ProteinLevel / behavior2.MaxSaturation) : 0f):F3} protein={behavior2.ProteinLevel:F1} maxSaturation={behavior2.MaxSaturation:F1}");
                    int num2 = entity.WatchedAttributes.GetInt("rf-orc-state");
                    InlineArray5<object> buffer2 = default;
                    buffer2[0] = num2;
                    buffer2[1] = (num2 & 1) != 0;
                    buffer2[2] = (num2 & 2) != 0;
                    buffer2[3] = (num2 & 4) != 0;
                    buffer2[4] = OrcState.BloodedSecondsLeft(entity);
                    string text4 = string.Format("state={0} (burn={1} frenzy={2} blooded={3} bloodedSecondsLeft={4:F0})", (ReadOnlySpan<object?>)buffer2);
                    InlineArray5<object> buffer3 = default;
                    buffer3[0] = player.PlayerName;
                    buffer3[1] = flag;
                    buffer3[2] = text2;
                    buffer3[3] = text3;
                    buffer3[4] = text4;
                    return TextCommandResult.Success(string.Format("player={0} orc={1} {2} {3} {4}", (ReadOnlySpan<object?>)buffer3));
                })
                .EndSubCommand()
                .BeginSubCommand("setband")
                .WithDescription("Force-set a band directly (testing only) -- bypasses hysteresis, applies stats and the size target -- for the calling player, or a named online player.")
                .WithArgs(parsers.Word("band", new string[6] { "lean", "standard", "bulky", "0", "1", "2" }), parsers.OptionalWord("player"))
                .HandleWith((TextCommandCallingArgs args) =>
                {
                    IPlayer player = ResolveTargetPlayer(api, args, (string)args[1]);
                    if (player == null)
                    {
                        return TextCommandResult.Error("No such player online.");
                    }
                    BandBehavior behavior = player.Entity.GetBehavior<BandBehavior>();
                    if (behavior == null)
                    {
                        return TextCommandResult.Success("BandBehavior not attached to this entity (relog after a fresh deploy?).");
                    }
                    string text = (string)args[0];
                    string text2 = text?.ToLowerInvariant() ?? "";
                    BandBehavior.Band? band;
                    switch (text2)
                    {
                    case "lean":
                    case "0":
                        band = BandBehavior.Band.Lean;
                        break;
                    case "standard":
                    case "1":
                        band = BandBehavior.Band.Standard;
                        break;
                    case "bulky":
                    case "2":
                        band = BandBehavior.Band.Bulky;
                        break;
                    default:
                        band = null;
                        break;
                    }
                    BandBehavior.Band? band2 = band;
                    if (!band2.HasValue)
                    {
                        return TextCommandResult.Success(string.Format("Unrecognized band '{0}' (raw arg: '{1}') -- use lean/standard/bulky or 0/1/2.", text2, text ?? "(null)"));
                    }
                    behavior.ForceBand(band2.Value);
                    return TextCommandResult.Success($"{player.PlayerName}'s band forced to {band2.Value} (parsed from '{text}').");
                })
                .EndSubCommand();
        }

        private static IPlayer? ResolveTargetPlayer(ICoreServerAPI api, TextCommandCallingArgs args, string? name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return args.Caller.Player;
            }
            IPlayer[] allOnlinePlayers = api.World.AllOnlinePlayers;
            foreach (IPlayer player in allOnlinePlayers)
            {
                if (string.Equals(player.PlayerName, name, StringComparison.OrdinalIgnoreCase))
                {
                    return player;
                }
            }
            return null;
        }

        // LOAD-BEARING: originally written for the PHASE0-DIAG diagnostics below, but
        // BandBehavior now depends on these too for real band-size writes -- not safe to delete
        // alongside a PHASE0-DIAG cleanup pass. Kept `internal` so BandBehavior.cs can call them directly.

        // Looked up via Entity.GetBehavior(string) + reflection so rfmechanics does not need a compile-time reference to PlayerModelLib.dll.
        internal const string PmlSkinBehaviorPropertyName = "skinnableplayercustommodel";

        internal static EntityBehavior? GetPmlSkinBehavior(Entity entity)
        {
            return entity.GetBehavior(PmlSkinBehaviorPropertyName);
        }

        internal static string DescribePmlCurrentSize(Entity entity)
        {
            EntityBehavior? behavior = GetPmlSkinBehavior(entity);
            if (behavior == null)
                return "(behavior absent)";

            PropertyInfo? prop = behavior.GetType().GetProperty("CurrentSize");
            object? value = prop?.GetValue(behavior);
            return value is float f ? f.ToString("F3") : "(CurrentSize unavailable)";
        }

        // Mirrors CustomModelsSystem.HandleChangePlayerModelSizePacket exactly: SetFloat("entitySize", ...) followed by an explicit UpdateEntityProperties() call, never touching PML's client packet path.
        internal static bool TryUpdatePmlEntityProperties(Entity entity, out string message)
        {
            EntityBehavior? behavior = GetPmlSkinBehavior(entity);
            if (behavior == null)
            {
                message = "PlayerSkinBehavior absent (is PlayerModelLib installed and its behaviors.json patch applied?).";
                return false;
            }

            MethodInfo? method = behavior.GetType().GetMethod("UpdateEntityProperties");
            if (method == null)
            {
                message = "PlayerSkinBehavior found but UpdateEntityProperties not found via reflection (PML version mismatch?).";
                return false;
            }

            method.Invoke(behavior, null);
            message = "UpdateEntityProperties invoked.";
            return true;
        }

        // PHASE0-DIAG -- remove before release. No gameplay behavior: read/write of
        // diagnostic-only state (rf-p0-marker) plus a direct mirror of PlayerModelLib's own
        // entitySize write pattern.

        private const string P0MarkerKey = "rf-p0-marker";

        private void RegisterPhase0Commands(ICoreServerAPI api)
        {
            CommandArgumentParsers parsers = api.ChatCommands.Parsers;

            api.ChatCommands.Create("rfphase0")
                .WithDescription("PHASE0-DIAG — orc phase 0 verification diagnostics. Remove before release.")
                .RequiresPrivilege(Privilege.root)
                .BeginSubCommand("marker")
                    .WithDescription("Get/set entity.Attributes[\"rf-p0-marker\"] on the calling player.")
                    .WithArgs(parsers.Word("action", new[] { "set", "get" }), parsers.OptionalFloat("value"))
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        string action = (string)args[0];
                        if (action == "set")
                        {
                            float value = (float)args[1];
                            player.Entity.Attributes.SetFloat(P0MarkerKey, value);
                            return TextCommandResult.Success(string.Format("rf-p0-marker set to {0:F3}", value));
                        }

                        float current = player.Entity.Attributes.GetFloat(P0MarkerKey, 0f);
                        return TextCommandResult.Success(string.Format("rf-p0-marker = {0:F3}", current));
                    })
                .EndSubCommand()
                .BeginSubCommand("entitysize")
                    .WithDescription("Set WatchedAttributes[\"entitySize\"] on the calling player, mirroring PML's own server-side write.")
                    .WithArgs(parsers.Float("value"))
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        float value = (float)args[0];
                        player.Entity.WatchedAttributes.SetFloat("entitySize", value);
                        TryUpdatePmlEntityProperties(player.Entity, out string message);
                        return TextCommandResult.Success(string.Format("entitySize set to {0:F3}. {1}", value, message));
                    })
                .EndSubCommand()
                .BeginSubCommand("dump")
                    .WithDescription("Dump phase0 diagnostic state for the calling player.")
                    .HandleWith(args =>
                    {
                        IPlayer player = args.Caller.Player;
                        if (player == null)
                            return TextCommandResult.Success("No player context.");

                        Entity entity = player.Entity;
                        float marker = entity.Attributes.GetFloat(P0MarkerKey, 0f);
                        float entitySize = entity.WatchedAttributes.GetFloat("entitySize", 0f);
                        string pmlCurrentSize = DescribePmlCurrentSize(entity);
                        Vec2f collisionBox = entity.Properties.CollisionBoxSize;
                        float clientSize = entity.Properties.Client.Size;
                        float eyeHeight = (float)entity.Properties.EyeHeight;
                        float localEyePosY = (float)entity.LocalEyePos.Y;

                        var hunger = entity.GetBehavior<EntityBehaviorHunger>();
                        string hungerStr = hunger == null
                            ? "(no hunger behavior)"
                            : string.Format(
                                "sat={0:F1}/{1:F1} fruit={2:F1} veg={3:F1} protein={4:F1} grain={5:F1} dairy={6:F1}",
                                hunger.Saturation, hunger.MaxSaturation, hunger.FruitLevel, hunger.VegetableLevel,
                                hunger.ProteinLevel, hunger.GrainLevel, hunger.DairyLevel);

                        string msg = string.Format(
                            "marker={0:F3} entitySize(attr)={1:F3} pmlCurrentSize={2} collisionBox=({3:F3},{4:F3}) clientSize={5:F3} eyeHeight={6:F3} localEyePosY={7:F3} {8}",
                            marker, entitySize, pmlCurrentSize, collisionBox.X, collisionBox.Y, clientSize, eyeHeight, localEyePosY, hungerStr);

                        return TextCommandResult.Success(msg);
                    })
                .EndSubCommand();
        }
    }
}
