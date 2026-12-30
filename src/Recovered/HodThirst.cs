using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

internal static class HodThirst
{
    private const string ModId = "hydrateordiedrate";

    private const string SystemName = "HydrateOrDiedrate.HydrateOrDiedrateModSystem";

    private const string BehaviorTypeName = "HydrateOrDiedrate.EntityBehaviorThirst";

    private static Type? boundSystemType;

    private static MethodInfo? modifyThirst;

    private static bool bindFailureLogged;

    internal static bool TryBind(ICoreAPI api)
    {
        if (!api.ModLoader.IsModEnabled("hydrateordiedrate"))
        {
            return false;
        }
        Type type = api.ModLoader.GetModSystem("HydrateOrDiedrate.HydrateOrDiedrateModSystem")?.GetType();
        if (type == null)
        {
            return BindFailed(api, "HydrateOrDiedrate.HydrateOrDiedrateModSystem");
        }
        if (type == boundSystemType)
        {
            return true;
        }
        MethodInfo methodInfo = type.Assembly.GetType("HydrateOrDiedrate.EntityBehaviorThirst")?.GetMethod("ModifyThirst", BindingFlags.Instance | BindingFlags.Public, null, new Type[2]
        {
            typeof(float),
            typeof(float)
        }, null);
        if (methodInfo == null)
        {
            return BindFailed(api, "EntityBehaviorThirst.ModifyThirst");
        }
        modifyThirst = methodInfo;
        boundSystemType = type;
        return true;
    }

    internal static EntityBehavior? GetBehavior(Entity entity)
    {
        return entity.GetBehavior("thirst");
    }

    internal static float CurrentThirst(Entity entity)
    {
        return entity.WatchedAttributes.GetTreeAttribute("thirst")?.GetFloat("currentThirst") ?? 0f;
    }

    internal static void ModifyThirst(EntityBehavior behavior, float amount)
    {
        modifyThirst?.Invoke(behavior, new object[2] { amount, 0f });
    }

    private static bool BindFailed(ICoreAPI api, string member)
    {
        if (!bindFailureLogged)
        {
            bindFailureLogged = true;
            api.Logger.Warning("[rfmechanics] Hydrate or Diedrate {0} unavailable via reflection; Frog water thirst effects off.", member);
        }
        return false;
    }
}
