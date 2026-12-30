using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class GoblinPanicRunModSystem : ModSystem
{
    private sealed class Panic
    {
        internal readonly EntityPlayer Self;

        internal readonly long StartMs;

        internal Panic(EntityPlayer self, long startMs)
        {
            Self = self;
            StartMs = startMs;
        }
    }

    private const string BonusName = "panic";

    private static readonly Dictionary<string, Panic> active = new Dictionary<string, Panic>();

    private static readonly Dictionary<string, long> lastStartMs = new Dictionary<string, long>();

    private static readonly Dictionary<long, Dictionary<string, long>> lastGoblinDamageMs = new Dictionary<long, Dictionary<string, long>>();

    private static long lastPruneMs;

    private ICoreServerAPI? sapi;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        double num = RFMechanicsModSystem.Config?.GoblinPanicPollSeconds ?? 0.5;
        api.Event.RegisterGameTickListener(Poll, Math.Max(50, (int)(num * 1000.0)));
        api.Event.PlayerDisconnect += (IServerPlayer player) =>
        {
            active.Remove(player.PlayerUID);
        };
    }

    internal static void OnGoblinDamage(EntityPlayer goblin, Entity victim, long nowMs, RFMechanicsConfig cfg)
    {
        if (cfg.EnableGoblinPanicRun)
        {
            if (!lastGoblinDamageMs.TryGetValue(victim.EntityId, out Dictionary<string, long> value))
            {
                value = new Dictionary<string, long>();
                lastGoblinDamageMs[victim.EntityId] = value;
            }
            value[goblin.PlayerUID] = nowMs;
            if (active.TryGetValue(goblin.PlayerUID, out Panic value2) && GoblinPanicRules.ShouldEnd(nowMs - value2.StartMs, Ms(cfg.GoblinPanicSeconds), stillTargeted: true, goblinDealtDamage: true))
            {
                End(goblin.PlayerUID);
            }
        }
    }

    private void Poll(float dt)
    {
        if (sapi == null)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableGoblinPanicRun)
        {
            string[] array = active.Keys.ToArray();
            for (int i = 0; i < array.Length; i++)
            {
                End(array[i]);
            }
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        long provokedWindowMs = Ms(config.GoblinPanicProvokedSeconds);
        PruneDamage(elapsedMilliseconds, provokedWindowMs);
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            EntityPlayer entity = player.Entity;
            if (entity == null)
            {
                continue;
            }
            string playerUID = player.PlayerUID;
            bool flag = active.TryGetValue(playerUID, out Panic value);
            if (flag && value.Self != entity)
            {
                active.Remove(playerUID);
                flag = false;
            }
            if (!entity.Alive || !GoblinScoutingPatch.IsGoblin(entity, config))
            {
                if (flag)
                {
                    End(playerUID);
                }
                continue;
            }
            if (flag)
            {
                bool stillTargeted = Scan(entity, config, elapsedMilliseconds, out var provokedAgoMs) && GoblinPanicRules.IsUnprovoked(provokedAgoMs, provokedWindowMs);
                if (GoblinPanicRules.ShouldEnd(elapsedMilliseconds - value.StartMs, Ms(config.GoblinPanicSeconds), stillTargeted, goblinDealtDamage: false))
                {
                    End(playerUID);
                }
                continue;
            }
            long cooldownLeftMs = GoblinPanicRules.CooldownLeftMs(lastStartMs.TryGetValue(playerUID, out var value2), value2, elapsedMilliseconds, Ms(config.GoblinPanicCooldownSeconds));
            bool mounted = entity.MountedOn != null;
            bool swimming = entity.Swimming;
            if (GoblinPanicRules.ShouldStart(targeted: true, long.MaxValue, provokedWindowMs, cooldownLeftMs, mounted, swimming, enabled: true) && GoblinPanicRules.ShouldStart(Scan(entity, config, elapsedMilliseconds, out var provokedAgoMs2), provokedAgoMs2, provokedWindowMs, cooldownLeftMs, mounted, swimming, config.EnableGoblinPanicRun))
            {
                active[playerUID] = new Panic(entity, elapsedMilliseconds);
                lastStartMs[playerUID] = elapsedMilliseconds;
                GoblinTimedSpeed.Set(entity, "panic", config.GoblinPanicSpeedGain, config.GoblinPanicSeconds);
            }
        }
    }

    private bool Scan(EntityPlayer goblin, RFMechanicsConfig cfg, long nowMs, out long provokedAgoMs)
    {
        provokedAgoMs = 0L;
        float num = (float)cfg.GoblinPanicScanBlocks;
        if (!(num > 0f))
        {
            return false;
        }
        bool flag = false;
        long num2 = 0L;
        Entity[] entitiesAround = sapi.World.GetEntitiesAround(goblin.Pos.XYZ, num, num, (Entity e) => e.Alive && !(e is EntityPlayer));
        foreach (Entity entity in entitiesAround)
        {
            if (ChasesGoblin(entity, goblin))
            {
                long num4 = ProvokedAgoMs(entity.EntityId, goblin.PlayerUID, nowMs);
                if (!flag || num4 > num2)
                {
                    num2 = num4;
                }
                flag = true;
            }
        }
        provokedAgoMs = num2;
        return flag;
    }

    private static bool ChasesGoblin(Entity creature, EntityPlayer goblin)
    {
        IAiTask[] array = creature.GetBehavior<EntityBehaviorTaskAI>()?.TaskManager?.ActiveTasksBySlot;
        if (array == null)
        {
            return false;
        }
        IAiTask[] array2 = array;
        foreach (IAiTask aiTask in array2)
        {
            Entity entity;
            if (aiTask is AiTaskBaseTargetable aiTaskBaseTargetable)
            {
                entity = aiTaskBaseTargetable.TargetEntity;
            }
            else
            {
                entity = ((!(aiTask is AiTaskBaseTargetableR aiTaskBaseTargetableR)) ? null : aiTaskBaseTargetableR.TargetEntity);
            }
            Entity entity2 = entity;
            if (entity2 != null)
            {
                bool flag = ((aiTask is AiTaskSeekEntity || aiTask is AiTaskMeleeAttack || aiTask is AiTaskSeekEntityR || aiTask is AiTaskMeleeAttackR) ? true : false);
                bool seekOrMeleeTask = flag;
                if (GoblinPanicRules.CountsAsChase(creature is EntityPlayer, seekOrMeleeTask, entity2.EntityId == goblin.EntityId))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static long ProvokedAgoMs(long creatureId, string goblinUid, long nowMs)
    {
        if (lastGoblinDamageMs.TryGetValue(creatureId, out Dictionary<string, long> value) && value.TryGetValue(goblinUid, out var value2))
        {
            return nowMs - value2;
        }
        return long.MaxValue;
    }

    private static void PruneDamage(long nowMs, long provokedWindowMs)
    {
        if (lastGoblinDamageMs.Count == 0 || nowMs - lastPruneMs < provokedWindowMs)
        {
            return;
        }
        lastPruneMs = nowMs;
        long[] array = lastGoblinDamageMs.Keys.ToArray();
        foreach (long key in array)
        {
            Dictionary<string, long> dictionary = lastGoblinDamageMs[key];
            string[] array2 = dictionary.Keys.ToArray();
            foreach (string key2 in array2)
            {
                if (nowMs - dictionary[key2] >= provokedWindowMs)
                {
                    dictionary.Remove(key2);
                }
            }
            if (dictionary.Count == 0)
            {
                lastGoblinDamageMs.Remove(key);
            }
        }
    }

    private static void End(string uid)
    {
        if (active.Remove(uid, out Panic value))
        {
            GoblinTimedSpeed.Set(value.Self, "panic", 0.0, 0.0);
        }
    }

    private static long Ms(double seconds)
    {
        return (long)(seconds * 1000.0);
    }

    public override void Dispose()
    {
        active.Clear();
        lastStartMs.Clear();
        lastGoblinDamageMs.Clear();
        lastPruneMs = 0L;
        base.Dispose();
    }
}
