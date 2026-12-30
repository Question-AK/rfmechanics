using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;
using System;
using System.Collections;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace rfmechanics
{
    /// <summary>
    /// Sole source of "what race is this player" -- no float, no thresholds, no census. Attached
    /// to every player entity on both sides (seraph-elfidentity.json) -- BranchyLeavesPassthroughPatch's
    /// per-substep read needs the client-side instance too; a server-only attach was the exact bug
    /// fixed in elf-leaf-passthrough-troubleshooting-handover.md. Registered under the historical
    /// "rfelfidentity" key (originally elf-only, now race-general) -- kept as-is since it's an
    /// entity-behavior JSON attachment key, not user-facing.
    /// </summary>
    public class PlayerRaceBehavior : EntityBehavior
    {
        private const string HungerDrainStatSource = "rf-elf-attunement";

        private float accum;

        private Action? onRaceSignal;

        private Action? onExtraTraits;

        private FrogPressureResist? pressureResist;

        private FrogCamouflage? camouflage;

        private static PropertyInfo? pmlCustomModels;

        private static PropertyInfo? pmlSizeRange;

        private static FieldInfo? pmlRangeX;

        private static FieldInfo? pmlRangeY;

        private static bool pmlSizeRangeUnavailableLogged;

        private const float VanillaBaseMaxSaturation = 1500f;

        /// <summary>Cached race result. Nothing outside this behavior may walk
        /// CharacterSystem.HasTrait on a hot path -- every consumer reads this field directly.</summary>
        public PlayerRace Race { get; private set; }

        /// <summary>Derived from Race rather than stored separately, so there's exactly one cache.</summary>
        public bool IsElf => Race == PlayerRace.Elf;

        private bool ClampsEntitySize
        {
            get
            {
                if (entity.World.Side == EnumAppSide.Server)
                {
                    return entity.Api.ModLoader.IsModEnabled("playermodellib");
                }
                return false;
            }
        }

        public PlayerRaceBehavior(Entity entity) : base(entity) { }

        public override string PropertyName() => "rfelfidentity";

        /// <summary>Runs once per entity (re)creation, before the first OnGameTick -- refreshes
        /// Race immediately so consumers (leaf filter, zoom, tree proximity, race ability
        /// hotkey) never read a false negative for the first tick interval after chunk
        /// load/reconnect.</summary>
        public override void Initialize(EntityProperties properties, JsonObject attributes)
        {
            base.Initialize(properties, attributes);
            RefreshRaceCache();
            if (entity.World.Side == EnumAppSide.Server)
            {
                ApplyKnockbackResistance();
            }
            if (ClampsEntitySize)
            {
                entity.WatchedAttributes.RegisterModifiedListener("entitySize", ClampEntitySize);
            }
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableRaceChangeRefresh)
            {
                RegisterRaceChangeListeners();
            }
        }

        private void RegisterRaceChangeListeners()
        {
            onRaceSignal = OnRaceSignal;
            onExtraTraits = RefreshRaceCache;
            entity.WatchedAttributes.RegisterModifiedListener("characterClass", onRaceSignal);
            entity.WatchedAttributes.RegisterModifiedListener("skinModel", onRaceSignal);
            entity.WatchedAttributes.RegisterModifiedListener("extraTraits", onExtraTraits);
        }

        private void OnRaceSignal()
        {
            RefreshRaceCache();
            if (entity.World.Side != EnumAppSide.Server)
            {
                return;
            }
            entity.World.RegisterCallback((float _) =>
            {
                if (onRaceSignal != null)
                {
                    entity.WatchedAttributes.MarkPathDirty("extraTraits");
                }
            }, 0);
        }

        private void UnregisterModifiedListeners()
        {
            if (onRaceSignal != null)
            {
                entity.WatchedAttributes.UnregisterListener(onRaceSignal);
            }
            if (onExtraTraits != null)
            {
                entity.WatchedAttributes.UnregisterListener(onExtraTraits);
            }
            onRaceSignal = (onExtraTraits = null);
        }

        public override void OnEntitySpawn()
        {
            base.OnEntitySpawn();
            if (ClampsEntitySize)
            {
                ClampEntitySize();
            }
            (pressureResist ?? (pressureResist = new FrogPressureResist(this))).Attach();
        }

        public override void OnEntityLoaded()
        {
            base.OnEntityLoaded();
            (pressureResist ?? (pressureResist = new FrogPressureResist(this))).Attach();
        }

        public override void OnEntityDespawn(EntityDespawnData despawn)
        {
            UnregisterModifiedListeners();
            pressureResist?.Detach();
            camouflage?.Restore();
            base.OnEntityDespawn(despawn);
        }

        private void TickCamouflage(float deltaTime, RFMechanicsConfig cfg)
        {
            if (Race == PlayerRace.Frog && entity.Api is ICoreClientAPI capi)
            {
                (camouflage ?? (camouflage = new FrogCamouflage(entity, capi))).Tick(deltaTime, cfg);
            }
            else
            {
                camouflage?.Restore();
            }
        }

        private void ClampEntitySize()
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null || !config.EnableEntitySizeClamp || !TryGetModelSizeRange(out var min, out var max))
            {
                return;
            }
            if (Race == PlayerRace.Orc && config.EnableBands)
            {
                OrcBandTriple bandSizes = config.BandSizes;
                if (bandSizes != null)
                {
                    min = Math.Min(min, (float)Math.Min(bandSizes.Lean, Math.Min(bandSizes.Standard, bandSizes.Bulky)));
                    max = Math.Max(max, (float)Math.Max(bandSizes.Lean, Math.Max(bandSizes.Standard, bandSizes.Bulky)));
                    if (config.EnableOrcBiggest)
                    {
                        max = Math.Max(max, (float)config.OrcBiggestSize);
                    }
                }
            }
            float num = entity.WatchedAttributes.GetFloat("entitySize", 1f);
            float num2 = GameMath.Clamp(float.IsNaN(num) ? 1f : num, min, max);
            if (num2 != num)
            {
                entity.WatchedAttributes.SetFloat("entitySize", num2);
            }
        }

        private bool TryGetModelSizeRange(out float min, out float max)
        {
            min = (max = 0f);
            object modSystem = entity.Api.ModLoader.GetModSystem("PlayerModelLib.CustomModelsSystem");
            if (modSystem == null)
            {
                return SizeRangeUnavailable("CustomModelsSystem");
            }
            if (!(Property(ref pmlCustomModels, modSystem.GetType(), "CustomModels")?.GetValue(modSystem) is IDictionary dictionary))
            {
                return SizeRangeUnavailable("CustomModelsSystem.CustomModels");
            }
            string key = entity.WatchedAttributes.GetString("skinModel", "seraph") ?? "seraph";
            object obj = (dictionary.Contains(key) ? dictionary[key] : null);
            if (obj == null)
            {
                return false;
            }
            object obj2 = Property(ref pmlSizeRange, obj.GetType(), "SizeRange")?.GetValue(obj);
            if (obj2 == null)
            {
                return SizeRangeUnavailable("CustomModelData.SizeRange");
            }
            if (!(Field(ref pmlRangeX, obj2.GetType(), "X")?.GetValue(obj2) is float num) || !(Field(ref pmlRangeY, obj2.GetType(), "Y")?.GetValue(obj2) is float num2) || !(num <= num2))
            {
                return SizeRangeUnavailable("CustomModelData.SizeRange.X/Y");
            }
            min = num;
            max = num2;
            return true;
        }

        private bool SizeRangeUnavailable(string member)
        {
            if (!pmlSizeRangeUnavailableLogged)
            {
                pmlSizeRangeUnavailableLogged = true;
                entity.Api.Logger.Warning("[rfmechanics] PlayerModelLib {0} unavailable via reflection; entitySize clamp skipped.", member);
            }
            return false;
        }

        internal static PropertyInfo? Property(ref PropertyInfo? cache, Type type, string name)
        {
            if (cache?.ReflectedType != type)
            {
                cache = type.GetProperty(name);
            }
            return cache;
        }

        private static FieldInfo? Field(ref FieldInfo? cache, Type type, string name)
        {
            if (cache?.ReflectedType != type)
            {
                cache = type.GetField(name);
            }
            return cache;
        }

        public override void OnGameTick(float deltaTime)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null)
            {
                return;
            }
            if (entity.World.Side == EnumAppSide.Server)
            {
                ApplyStomachMultiplier();
            }
            else
            {
                TickCamouflage(deltaTime, config);
            }
            accum += deltaTime;
            if (!(accum < (float)config.ElfIdentityTickInterval))
            {
                accum = 0f;
                RefreshRaceCache();
                if (entity.World.Side == EnumAppSide.Server)
                {
                    ApplyOrClearHungerDrain(config);
                    ApplyKnockbackResistance();
                    ElfBowAimSync.Apply(entity, IsElf, config);
                }
            }
        }

        private void ApplyKnockbackResistance()
        {
            float num = ((Race == PlayerRace.Dwarf) ? 1f : (entity.World.GetEntityType(entity.Code)?.KnockbackResistance ?? 0f));
            if (entity.Properties.KnockbackResistance != num)
            {
                entity.Properties.KnockbackResistance = num;
            }
        }

        private void ApplyStomachMultiplier()
        {
            EntityBehaviorHunger behavior = entity.GetBehavior<EntityBehaviorHunger>();
            if (behavior != null && entity.Alive)
            {
                float blended = entity.Stats.GetBlended("maxSaturationFactor");
                float num = 1500f * blended;
                if (Math.Abs(behavior.MaxSaturation - num) > 0.5f)
                {
                    behavior.MaxSaturation = num;
                }
            }
        }

        /// <summary>Re-derives the hunger-drain stat every identity tick rather than only on a
        /// change. ElfAttunementBehavior never cleared this key on despawn (only flushed its own
        /// float), so a save carrying a stale entry from before this rename self-heals within one
        /// tick interval instead of needing a one-time migration pass.</summary>
        private void ApplyOrClearHungerDrain(RFMechanicsConfig cfg)
        {
            if (!IsElf || !cfg.EnableElfHungerDrainReduction)
            {
                entity.Stats.Remove("hungerrate", HungerDrainStatSource);
                return;
            }

            entity.Stats.Set("hungerrate", HungerDrainStatSource, (float)cfg.ElfHungerRateMult - 1f);
        }

        /// <summary>Races are mutually exclusive per player (per commit 11d2e0e's own stated
        /// assumption), so the first trait match wins -- order among the races doesn't matter in
        /// practice, only that every race gets checked.</summary>
        private void RefreshRaceCache()
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null)
            {
                Race = PlayerRace.None;
                return;
            }
            if (!(entity is EntityPlayer entityPlayer))
            {
                Race = PlayerRace.None;
                return;
            }
            IPlayer iplayer = entityPlayer.World.PlayerByUid(entityPlayer.PlayerUID);
            if (RaceTraits.HasTrait(iplayer, config.ElfTraitCode))
            {
                Race = PlayerRace.Elf;
            }
            else if (RaceTraits.HasTrait(iplayer, config.DwarfTraitCode))
            {
                Race = PlayerRace.Dwarf;
            }
            else if (RaceTraits.HasTrait(iplayer, config.OrcTraitCode))
            {
                Race = PlayerRace.Orc;
            }
            else if (RaceTraits.HasTrait(iplayer, config.GoblinTraitCode))
            {
                Race = PlayerRace.Goblin;
            }
            else if (RaceTraits.HasTrait(iplayer, config.HalfGiantTraitCode))
            {
                Race = PlayerRace.HalfGiant;
            }
            else if (RaceTraits.HasTrait(iplayer, config.FrogTraitCode))
            {
                Race = PlayerRace.Frog;
            }
            else if (RaceTraits.HasTrait(iplayer, config.GnomeTraitCode))
            {
                Race = PlayerRace.Gnome;
            }
            else if (RaceTraits.HasTrait(iplayer, config.HalflingTraitCode))
            {
                Race = PlayerRace.Halfling;
            }
            else
            {
                Race = PlayerRace.None;
            }
        }
    }
}
