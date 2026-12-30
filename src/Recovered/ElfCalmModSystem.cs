using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfCalmModSystem : ModSystem
{
    private const int TickMs = 2000;

    private const string Category = "animalSeekingRange";

    private const string BreakCode = "rfmechanics-elfcalm-break";

    private const string ShareCode = "rfmechanics-elfcalm-share";

    private const string TraitStatCode = "trait";

    private const string SenseCode = "rfmechanics-elfcalm-sense";

    private static ElfCalmModSystem? active;

    private readonly Dictionary<string, double> lastWoundSeconds = new Dictionary<string, double>();

    private readonly List<string> expiredWoundUids = new List<string>();

    private readonly Dictionary<string, bool> creatureByCode = new Dictionary<string, bool>();

    private readonly List<EntityPlayer> calmElves = new List<EntityPlayer>();

    private readonly List<EntityPlayer> companions = new List<EntityPlayer>();

    private readonly HashSet<long> elfEntityIds = new HashSet<long>();

    private readonly Dictionary<AssetLocation, bool> ignoredByCode = new Dictionary<AssetLocation, bool>();

    private string[]? ignoredPatterns;

    private ICoreServerAPI? sapi;

    private long tickId;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        active = this;
        api.Event.PlayerDisconnect += OnDisconnect;
        tickId = api.Event.RegisterGameTickListener(Tick, 2000);
    }

    internal static void OnDamage(EntityPlayer attacker, Entity victim)
    {
        active?.QueueWound(attacker, victim);
    }

    private void QueueWound(EntityPlayer attacker, Entity victim)
    {
        if (sapi != null)
        {
            double now = (double)sapi.World.ElapsedMilliseconds / 1000.0;
            sapi.Event.EnqueueMainThreadTask(() =>
            {
                ApplyWound(attacker, victim, now);
            }, "rfmechanics:elfcalm-wound");
        }
    }

    private void ApplyWound(EntityPlayer attacker, Entity victim, double now)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableElfCalm && RaceTraits.HasTrait(attacker.Player, config.ElfTraitCode) && IsCreature(victim))
        {
            lastWoundSeconds[attacker.PlayerUID] = now;
            if (attacker.Alive)
            {
                ApplyBreak(attacker);
            }
        }
    }

    private bool IsCreature(Entity victim)
    {
        if (!(victim is EntityAgent))
        {
            return false;
        }
        string text = victim.Code?.ToString() ?? "";
        bool flag = victim is EntityPlayer;
        if (!flag && creatureByCode.TryGetValue(text, out var value))
        {
            return value;
        }
        string[] tags = sapi.EntityTagRegistry.SlowEnumerateTagNames(victim.Tags).ToArray();
        bool flag2 = ElfCalmRules.IsCreature(text, flag, tags);
        if (!flag)
        {
            creatureByCode[text] = flag2;
        }
        return flag2;
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        bool enableElfCalm = config.EnableElfCalm;
        double nowTotalSeconds = (double)sapi.World.ElapsedMilliseconds / 1000.0;
        if (!enableElfCalm)
        {
            lastWoundSeconds.Clear();
        }
        else
        {
            ElfCalmRules.PruneExpired(lastWoundSeconds, expiredWoundUids, nowTotalSeconds, config.ElfCalmBreakSeconds);
        }
        calmElves.Clear();
        companions.Clear();
        elfEntityIds.Clear();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            EntityPlayer entity = player.Entity;
            if (entity == null || entity.Api == null || !(player is IServerPlayer { ConnectionState: EnumClientState.Playing }))
            {
                continue;
            }
            if (!enableElfCalm || !entity.Alive)
            {
                RemoveStat(entity, "rfmechanics-elfcalm-break");
                RemoveStat(entity, "rfmechanics-elfcalm-share");
                continue;
            }
            if (!RaceTraits.HasTrait(player, config.ElfTraitCode))
            {
                RemoveStat(entity, "rfmechanics-elfcalm-break");
                companions.Add(entity);
                continue;
            }
            RemoveStat(entity, "rfmechanics-elfcalm-share");
            elfEntityIds.Add(entity.EntityId);
            if (lastWoundSeconds.TryGetValue(entity.PlayerUID, out var value) && !ElfCalmRules.BreakExpired(value, nowTotalSeconds, config.ElfCalmBreakSeconds))
            {
                ApplyBreak(entity);
                continue;
            }
            RemoveStat(entity, "rfmechanics-elfcalm-break");
            calmElves.Add(entity);
        }
        float value2 = (float)ElfCalmRules.ShareValue(config.ElfCalmShareValue);
        foreach (EntityPlayer companion in companions)
        {
            if (IsNearCalmElf(companion, config.ElfCalmShareRadius))
            {
                SetStat(companion, "rfmechanics-elfcalm-share", value2);
            }
            else
            {
                RemoveStat(companion, "rfmechanics-elfcalm-share");
            }
        }
    }

    private bool IsNearCalmElf(EntityPlayer companion, double radius)
    {
        foreach (EntityPlayer calmElf in calmElves)
        {
            if (calmElf.Pos.Dimension == companion.Pos.Dimension && ElfCalmRules.InShareRange(calmElf.Pos.X, calmElf.Pos.Y, calmElf.Pos.Z, companion.Pos.X, companion.Pos.Y, companion.Pos.Z, radius))
            {
                return true;
            }
        }
        return false;
    }

    internal static bool AdjustSense(EntityAgent creature, EntityPlayer player, double range)
    {
        ElfCalmModSystem elfCalmModSystem = active;
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (elfCalmModSystem == null || config == null || !config.EnableElfCalm)
        {
            return false;
        }
        EntityFloatStats entityFloatStats = player.Stats["animalSeekingRange"];
        if (entityFloatStats == null)
        {
            return false;
        }
        bool flag = elfCalmModSystem.elfEntityIds.Contains(player.EntityId);
        bool flag2 = TryGetPart(entityFloatStats, "rfmechanics-elfcalm-break", out var weighted);
        TryGetPart(entityFloatStats, "rfmechanics-elfcalm-share", out var weighted2);
        float num = weighted + weighted2;
        if (flag && TryGetPart(entityFloatStats, "trait", out var weighted3))
        {
            num += weighted3;
        }
        if (!flag && num == 0f)
        {
            return false;
        }
        double entry;
        if (elfCalmModSystem.IsIgnored(creature, config))
        {
            if (num == 0f)
            {
                return false;
            }
            entry = ElfCalmRules.CancelValue(num);
        }
        else
        {
            if ((!flag | flag2) || !config.EnableElfCalmSitting || !player.Controls.FloorSitting || player.MountedOn != null)
            {
                return false;
            }
            if (!ElfCalmRules.TrySittingEntry(entityFloatStats.GetBlended(), config.ElfCalmSittingRange, range, out entry))
            {
                return false;
            }
        }
        entityFloatStats.ValuesByKey["rfmechanics-elfcalm-sense"] = new EntityStat<float>
        {
            Value = (float)entry
        };
        return true;
    }

    internal static void ClearSense(EntityPlayer player)
    {
        player.Stats["animalSeekingRange"]?.ValuesByKey.Remove("rfmechanics-elfcalm-sense");
    }

    internal static bool ShouldStopFlee(EntityAgent creature, EntityPlayer target, double seekingRange)
    {
        ElfCalmModSystem elfCalmModSystem = active;
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (elfCalmModSystem == null || config == null)
        {
            return false;
        }
        int num;
        float num2;
        if (config.EnableElfCalm && config.EnableElfCalmFleeStop && elfCalmModSystem.elfEntityIds.Contains(target.EntityId) && !TryGetStat(target, "rfmechanics-elfcalm-break", out var _) && !elfCalmModSystem.IsIgnored(creature, config))
        {
            num = ((creature.Pos.Dimension == target.Pos.Dimension) ? 1 : 0);
            if (num != 0)
            {
                num2 = SensedBlend(creature, target, seekingRange);
                goto IL_007d;
            }
        }
        else
        {
            num = 0;
        }
        num2 = 1f;
        goto IL_007d;
        IL_007d:
        float blended = num2;
        return ElfCalmRules.ShouldStopFlee((byte)num != 0, creature.Pos.DistanceTo(target.Pos), seekingRange, blended, target.Controls.Sneak && target.OnGround, config.ElfCalmFleeStopMargin);
    }

    private static float SensedBlend(EntityAgent creature, EntityPlayer player, double range)
    {
        EntityFloatStats entityFloatStats = player.Stats["animalSeekingRange"];
        if (entityFloatStats == null)
        {
            return 1f;
        }
        bool flag = AdjustSense(creature, player, range);
        try
        {
            return entityFloatStats.GetBlended();
        }
        finally
        {
            if (flag)
            {
                ClearSense(player);
            }
        }
    }

    private bool IsIgnored(EntityAgent creature, RFMechanicsConfig cfg)
    {
        AssetLocation code = creature.Code;
        if (code == null)
        {
            return false;
        }
        if (ignoredPatterns != cfg.ElfCalmIgnoredBy)
        {
            ignoredByCode.Clear();
            ignoredPatterns = cfg.ElfCalmIgnoredBy;
        }
        if (!ignoredByCode.TryGetValue(code, out var value))
        {
            value = ElfCalmRules.IsIgnoredBy(code.ToString(), ignoredPatterns);
            ignoredByCode[code] = value;
        }
        return value;
    }

    private static bool TryGetPart(EntityFloatStats stat, string code, out float weighted)
    {
        if (stat.ValuesByKey.TryGetValue(code, out var value) && value != null)
        {
            weighted = value.Value * value.Weight;
            return true;
        }
        weighted = 0f;
        return false;
    }

    private static void ApplyBreak(EntityPlayer elf)
    {
        double traitEntry = (TryGetStat(elf, "trait", out var value) ? value : 0f);
        SetStat(elf, "rfmechanics-elfcalm-break", (float)ElfCalmRules.CancelValue(traitEntry));
    }

    private static bool TryGetStat(EntityPlayer player, string code, out float value)
    {
        EntityFloatStats entityFloatStats = player.Stats["animalSeekingRange"];
        if (entityFloatStats != null && entityFloatStats.ValuesByKey.TryGetValue(code, out var value2) && value2 != null)
        {
            value = value2.Value;
            return true;
        }
        value = 0f;
        return false;
    }

    private static void SetStat(EntityPlayer player, string code, float value)
    {
        if (!TryGetStat(player, code, out var value2) || !(Math.Abs(value2 - value) < 0.0001f))
        {
            player.Stats.Set("animalSeekingRange", code, value);
        }
    }

    private static void RemoveStat(EntityPlayer player, string code)
    {
        if (TryGetStat(player, code, out var _))
        {
            player.Stats.Remove("animalSeekingRange", code);
        }
    }

    private void OnDisconnect(IServerPlayer player)
    {
        EntityPlayer entity = player.Entity;
        if (entity != null)
        {
            RemoveStat(entity, "rfmechanics-elfcalm-break");
            RemoveStat(entity, "rfmechanics-elfcalm-share");
        }
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(tickId);
            sapi.Event.PlayerDisconnect -= OnDisconnect;
        }
        if (active == this)
        {
            active = null;
        }
        lastWoundSeconds.Clear();
        creatureByCode.Clear();
        elfEntityIds.Clear();
        ignoredByCode.Clear();
        base.Dispose();
    }
}
