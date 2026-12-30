using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

public static class OrcFlee
{
    private sealed class Scared
    {
        internal AiTaskFleeEntity Task;

        internal Entity From;

        internal long UntilMs;
    }

    private static readonly Dictionary<long, Scared> scared = new Dictionary<long, Scared>();

    private static readonly AccessTools.FieldRef<AiTaskFleeEntity, float>? SeekingRange = ((AccessTools.DeclaredField(typeof(AiTaskFleeEntity), "seekingRange")?.FieldType == typeof(float)) ? AccessTools.FieldRefAccess<AiTaskFleeEntity, float>("seekingRange") : null);

    private static readonly System.Func<AiTaskBaseTargetable, string, bool>? TargetsCode;

    public static bool Scare(EntityAgent creature, Entity from, float seconds)
    {
        if (creature == null || from == null || !(seconds > 0f) || SeekingRange == null)
        {
            return false;
        }
        AiTaskFleeEntity aiTaskFleeEntity = FleeTask(creature);
        if (!OrcBloodedFearRules.ScareCanStart(creature is EntityPlayer, creature.Alive, IsTame(creature), aiTaskFleeEntity != null))
        {
            return false;
        }
        long elapsedMilliseconds = creature.World.ElapsedMilliseconds;
        scared[creature.EntityId] = new Scared
        {
            Task = aiTaskFleeEntity,
            From = from,
            UntilMs = elapsedMilliseconds + (long)(seconds * 1000f)
        };
        Arm(aiTaskFleeEntity, from);
        return true;
    }

    internal static bool IsTame(Entity creature)
    {
        EntityProperties properties = creature.Properties;
        bool tamedType = properties != null && properties.Attributes?["tamed"].AsBool() == true;
        return OrcBloodedFearRules.IsTame(creature.WatchedAttributes.GetInt("generation"), tamedType, creature.WatchedAttributes.HasAttribute("ownedby"));
    }

    internal static bool TargetsPlayers(AiTaskBaseTargetable task)
    {
        if (TargetsCode != null)
        {
            return TargetsCode(task, "player");
        }
        return false;
    }

    internal static bool IsAttackTask(IAiTask task)
    {
        if (task is AiTaskSeekEntity || task is AiTaskMeleeAttack)
        {
            return true;
        }
        return false;
    }

    internal static bool Rearm(AiTaskFleeEntity task)
    {
        if (scared.Count == 0)
        {
            return false;
        }
        EntityAgent entity = task.entity;
        if (!scared.TryGetValue(entity.EntityId, out Scared value) || value.Task != task)
        {
            return false;
        }
        if (value.UntilMs <= entity.World.ElapsedMilliseconds || !value.From.Alive || !entity.Alive)
        {
            scared.Remove(entity.EntityId);
            return false;
        }
        return Arm(task, value.From);
    }

    private static bool Arm(AiTaskFleeEntity task, Entity from)
    {
        EntityAgent entity = task.entity;
        if (entity.Pos.Dimension != from.Pos.Dimension)
        {
            return false;
        }
        float num = SeekingRange(task);
        if (entity.Pos.SquareDistanceTo(from.Pos) > num * num)
        {
            return false;
        }
        task.InstaFleeFrom(from);
        return true;
    }

    private static AiTaskFleeEntity? FleeTask(EntityAgent creature)
    {
        List<IAiTask> list = creature.GetBehavior<EntityBehaviorTaskAI>()?.TaskManager?.AllTasks;
        if (list == null)
        {
            return null;
        }
        AiTaskFleeEntity aiTaskFleeEntity = null;
        foreach (IAiTask item in list)
        {
            if (item is AiTaskFleeEntity aiTaskFleeEntity2)
            {
                if (TargetsPlayers(aiTaskFleeEntity2))
                {
                    return aiTaskFleeEntity2;
                }
                if (aiTaskFleeEntity == null)
                {
                    aiTaskFleeEntity = aiTaskFleeEntity2;
                }
            }
        }
        return aiTaskFleeEntity;
    }

    internal static void Prune(long nowMs)
    {
        if (scared.Count == 0)
        {
            return;
        }
        List<long> list = null;
        foreach (KeyValuePair<long, Scared> item in scared)
        {
            if (item.Value.UntilMs <= nowMs)
            {
                (list ?? (list = new List<long>())).Add(item.Key);
            }
        }
        if (list == null)
        {
            return;
        }
        foreach (long item2 in list)
        {
            scared.Remove(item2);
        }
    }

    internal static void Clear()
    {
        scared.Clear();
    }

    static OrcFlee()
    {
        MethodInfo methodInfo = AccessTools.DeclaredMethod(typeof(AiTaskBaseTargetable), "IsTargetEntity", new Type[1] { typeof(string) });
        TargetsCode = (((object)methodInfo != null) ? AccessTools.MethodDelegate<System.Func<AiTaskBaseTargetable, string, bool>>(methodInfo) : null);
    }
}
