using System;
using System.Collections.Generic;
using System.Globalization;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class OrcBloodedFearModSystem : ModSystem
{
    private sealed class BloodedOrc
    {
        internal EntityPlayer Entity;

        internal long StartMs;
    }

    private const float BearScanBlocks = 24f;

    private const float BearScareSeconds = 3f;

    private static readonly Dictionary<long, BloodedOrc> blooded = new Dictionary<long, BloodedOrc>();

    private static readonly Dictionary<AssetLocation, bool> preyByCode = new Dictionary<AssetLocation, bool>();

    [ThreadStatic]
    private static AiTaskBaseTargetable? widenTask;

    [ThreadStatic]
    private static float widenVanillaRange;

    private ICoreServerAPI? sapi;

    internal static double FleeDistanceMul => OrcBloodedFearRules.FleeRange(1.0, RFMechanicsModSystem.Config?.OrcBloodedFleeRangeMul ?? 1.0);

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.RegisterGameTickListener(Poll, 1000);
        RegisterTestCommand(api);
    }

    private void Poll(float dt)
    {
        if (sapi == null)
        {
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        OrcFlee.Prune(elapsedMilliseconds);
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableOrcBloodedFear)
        {
            blooded.Clear();
            return;
        }
        HashSet<long> hashSet = new HashSet<long>();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            EntityPlayer entity = allOnlinePlayers[i].Entity;
            if (entity != null && entity.Alive && OrcState.IsBloodedOrc(entity))
            {
                hashSet.Add(entity.EntityId);
                if (!blooded.TryGetValue(entity.EntityId, out BloodedOrc value) || value.Entity != entity)
                {
                    blooded[entity.EntityId] = new BloodedOrc
                    {
                        Entity = entity,
                        StartMs = elapsedMilliseconds
                    };
                }
            }
        }
        if (blooded.Count != hashSet.Count)
        {
            List<long> list = new List<long>();
            foreach (long key in blooded.Keys)
            {
                if (!hashSet.Contains(key))
                {
                    list.Add(key);
                }
            }
            foreach (long item in list)
            {
                blooded.Remove(item);
            }
        }
        foreach (BloodedOrc value2 in blooded.Values)
        {
            ScareBears(value2, config);
        }
    }

    private void ScareBears(BloodedOrc entry, RFMechanicsConfig cfg)
    {
        EntityPlayer entity = entry.Entity;
        Entity[] entitiesAround = sapi.World.GetEntitiesAround(entity.Pos.XYZ, 24f, 24f, (Entity e) => e is EntityAgent && e.Alive && OrcBloodedFearRules.IsVanillaBear(e.Code.Domain, e.Code.Path));
        foreach (Entity entity2 in entitiesAround)
        {
            if (BearFlees(entity2, entry, cfg))
            {
                OrcFlee.Scare((EntityAgent)entity2, entity, 3f);
            }
        }
    }

    private static bool BearFlees(Entity bear, BloodedOrc entry, RFMechanicsConfig cfg)
    {
        if (!OrcFlee.IsTame(bear))
        {
            return OrcBloodedFearRules.BearFlees(bear.EntityId, entry.Entity.EntityId, entry.StartMs, cfg.OrcBloodedBearFleeChance);
        }
        return false;
    }

    internal static bool IsBloodedOrc(Entity? e)
    {
        if (e != null && blooded.ContainsKey(e.EntityId))
        {
            return OrcState.IsBloodedOrc(e);
        }
        return false;
    }

    internal static float WidenedRange(AiTaskFleeEntity task, float vanillaRange)
    {
        if (blooded.Count == 0 || task.WhenInEmotionStates != null)
        {
            return vanillaRange;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableOrcBloodedFear)
        {
            return vanillaRange;
        }
        float num = (float)OrcBloodedFearRules.FleeRange(vanillaRange, config.OrcBloodedFleeRangeMul);
        if (!(num > vanillaRange))
        {
            return vanillaRange;
        }
        EntityAgent entity = task.entity;
        if (!OrcFlee.TargetsPlayers(task) || !IsPrey(entity) || OrcFlee.IsTame(entity))
        {
            return vanillaRange;
        }
        foreach (BloodedOrc value in blooded.Values)
        {
            EntityPlayer entity2 = value.Entity;
            if (entity2.Alive && entity2.Pos.Dimension == entity.Pos.Dimension && entity.Pos.SquareDistanceTo(entity2.Pos) < num * num)
            {
                return num;
            }
        }
        return vanillaRange;
    }

    internal static void BeginWiden(AiTaskBaseTargetable task, float vanillaRange)
    {
        widenTask = task;
        widenVanillaRange = vanillaRange;
    }

    internal static void EndWiden()
    {
        widenTask = null;
    }

    internal static bool VanillaRangeFor(AiTaskBaseTargetable task, Entity e, out double range)
    {
        range = widenVanillaRange;
        if (widenTask != null && widenTask == task)
        {
            return !IsBloodedOrc(e);
        }
        return false;
    }

    internal static bool SenseResult(AiTaskBaseTargetable task, Entity e)
    {
        if (blooded.Count == 0)
        {
            return true;
        }
        EntityAgent entity = task.entity;
        bool flag = IsBloodedOrc(e);
        if (widenTask != null && widenTask == task && !flag)
        {
            return !OrcBloodedFearRules.OutsideVanillaRange(entity.Pos.SquareDistanceTo(e.Pos), widenVanillaRange);
        }
        if (!flag || !OrcFlee.IsAttackTask(task))
        {
            return true;
        }
        AssetLocation code = entity.Code;
        bool flag2 = OrcBloodedFearRules.IsVanillaWolf(code.Domain, code.Path);
        bool flag3 = !flag2 && OrcBloodedFearRules.IsVanillaBear(code.Domain, code.Path);
        if (!flag2 && !flag3)
        {
            return true;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null)
        {
            return true;
        }
        bool fleeingBear = flag3 && blooded.TryGetValue(e.EntityId, out BloodedOrc value) && BearFlees(entity, value, config);
        bool hitByOrc = OrcBloodedFearPatch.AttackedBy(task)?.EntityId == e.EntityId;
        return !OrcBloodedFearRules.HoldsAttack(bloodedOrc: true, flag2, fleeingBear, OrcFlee.IsTame(entity), attackTask: true, hitByOrc);
    }

    private static bool IsPrey(EntityAgent creature)
    {
        if (preyByCode.TryGetValue(creature.Code, out var value))
        {
            return value;
        }
        List<IAiTask> list = creature.GetBehavior<EntityBehaviorTaskAI>()?.TaskManager?.AllTasks;
        if (list == null)
        {
            return false;
        }
        bool fleesPlayersUngated = false;
        bool huntsPlayersUngated = false;
        foreach (IAiTask item in list)
        {
            if (item is AiTaskBaseTargetable { WhenInEmotionStates: null } aiTaskBaseTargetable && OrcFlee.TargetsPlayers(aiTaskBaseTargetable))
            {
                if (item is AiTaskFleeEntity)
                {
                    fleesPlayersUngated = true;
                }
                else if (OrcFlee.IsAttackTask(item))
                {
                    huntsPlayersUngated = true;
                }
            }
        }
        value = OrcBloodedFearRules.IsPrey(fleesPlayersUngated, huntsPlayersUngated);
        preyByCode[creature.Code] = value;
        return value;
    }

    private void RegisterTestCommand(ICoreServerAPI api)
    {
        if (Mod.Info.Version != null && Mod.Info.Version.Contains("-dev"))
        {
            api.ChatCommands.Create("orcbloodedfeartest").WithDescription("Orc Blooded fear test: blood <minutes> starts a fresh Blooded time (new bear rolls); end clears it.").RequiresPlayer()
                .RequiresPrivilege(Privilege.controlserver)
                .BeginSubCommand("blood")
                .WithDescription("Start a fresh Blooded time of <minutes> on the caller.")
                .IgnoreAdditionalArgs()
                .HandleWith(Blood)
                .EndSubCommand()
                .BeginSubCommand("end")
                .WithDescription("End the caller's Blooded time now.")
                .HandleWith(End)
                .EndSubCommand();
        }
    }

    private static TextCommandResult Blood(TextCommandCallingArgs args)
    {
        if (!double.TryParse(args.RawArgs.PopWord() ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !(result > 0.0))
        {
            return TextCommandResult.Error("Usage: /orcbloodedfeartest blood <minutes>");
        }
        EntityPlayer entityPlayer = args.Caller.Player?.Entity;
        if (entityPlayer == null)
        {
            return TextCommandResult.Error("No caller entity.");
        }
        blooded.Remove(entityPlayer.EntityId);
        OrcState.StartBlooded(entityPlayer, result);
        return TextCommandResult.Success("Blooded for " + result.ToString("0.##", CultureInfo.InvariantCulture) + " minutes; bear rolls start fresh on the next poll.");
    }

    private static TextCommandResult End(TextCommandCallingArgs args)
    {
        EntityPlayer entityPlayer = args.Caller.Player?.Entity;
        if (entityPlayer == null)
        {
            return TextCommandResult.Error("No caller entity.");
        }
        entityPlayer.WatchedAttributes.SetLong("rf-orc-blooded-until", 0L);
        OrcState.SetBit(entityPlayer, 4, value: false);
        blooded.Remove(entityPlayer.EntityId);
        return TextCommandResult.Success("Blooded time ended.");
    }

    public override void Dispose()
    {
        blooded.Clear();
        preyByCode.Clear();
        OrcFlee.Clear();
        base.Dispose();
    }
}
