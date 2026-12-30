using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

internal sealed class FrogPressureResist
{
    private const string AbyssalDepthsModId = "abyssaldepths";

    private const string AbyssalDepthsSystemName = "AbyssalDepths.AbyssalDepthsModSystem";

    private const string PressureBehaviorName = "AbyssalDepths.src.Entities.Behaviors.EntityBehaviorPressure";

    private const int PressureTickSafeDepthArg = 999;

    private static Type? boundSystemType;

    private static System.Func<IServerWorldAccessor, EntityPlayer, int, int>? getWaterDepth;

    private static PropertyInfo? adConfigProperty;

    private static FieldInfo? adBaseSafeDepthField;

    private static bool bindFailureLogged;

    private readonly PlayerRaceBehavior owner;

    private EntityBehaviorHealth? health;

    public FrogPressureResist(PlayerRaceBehavior owner)
    {
        this.owner = owner;
    }

    public void Attach()
    {
        if (health != null)
        {
            return;
        }
        Entity entity = owner.entity;
        if (entity.World.Side == EnumAppSide.Server && entity.Api.ModLoader.IsModEnabled("abyssaldepths") && TryBind(entity.Api))
        {
            health = entity.GetBehavior<EntityBehaviorHealth>();
            if (health != null)
            {
                health.onDamaged += OnDamaged;
            }
        }
    }

    public void Detach()
    {
        if (health != null)
        {
            health.onDamaged -= OnDamaged;
            health = null;
        }
    }

    private float OnDamaged(float damage, DamageSource src)
    {
        if (src.Source != EnumDamageSource.Drown || src.Type != EnumDamageType.Crushing || owner.Race != PlayerRace.Frog)
        {
            return damage;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableFrogPressureResist)
        {
            return damage;
        }
        if (!(owner.entity is EntityPlayer { World: IServerWorldAccessor world } entityPlayer))
        {
            return damage;
        }
        object obj = adConfigProperty?.GetValue(null);
        if (obj == null || !(adBaseSafeDepthField?.GetValue(obj) is int num))
        {
            return damage;
        }
        int num2 = getWaterDepth(world, entityPlayer, 999) - num;
        if (num2 < config.FrogPressureLayerOneMin || num2 > config.FrogPressureLayerOneMax)
        {
            return damage;
        }
        return damage * (float)config.FrogPressureLayerOneMul;
    }

    private static bool TryBind(ICoreAPI api)
    {
        Type type = api.ModLoader.GetModSystem("AbyssalDepths.AbyssalDepthsModSystem")?.GetType();
        if (type == null)
        {
            return BindFailed(api, "AbyssalDepths.AbyssalDepthsModSystem");
        }
        if (type == boundSystemType)
        {
            return true;
        }
        MethodInfo methodInfo = type.Assembly.GetType("AbyssalDepths.src.Entities.Behaviors.EntityBehaviorPressure")?.GetMethod("GetWaterDepth", BindingFlags.Static | BindingFlags.Public, null, new Type[3]
        {
            typeof(IServerWorldAccessor),
            typeof(EntityPlayer),
            typeof(int)
        }, null);
        if (methodInfo?.ReturnType != typeof(int))
        {
            return BindFailed(api, "EntityBehaviorPressure.GetWaterDepth");
        }
        PropertyInfo property = type.GetProperty("Config", BindingFlags.Static | BindingFlags.Public);
        FieldInfo fieldInfo = property?.PropertyType.GetField("BaseSafeDepth");
        if (fieldInfo?.FieldType != typeof(int))
        {
            return BindFailed(api, "AbyssalDepthsModSystem.Config.BaseSafeDepth");
        }
        getWaterDepth = methodInfo.CreateDelegate<System.Func<IServerWorldAccessor, EntityPlayer, int, int>>();
        adConfigProperty = property;
        adBaseSafeDepthField = fieldInfo;
        boundSystemType = type;
        return true;
    }

    private static bool BindFailed(ICoreAPI api, string member)
    {
        if (!bindFailureLogged)
        {
            bindFailureLogged = true;
            api.Logger.Warning("[rfmechanics] Abyssal Depths {0} unavailable via reflection; Frog pressure resist off.", member);
        }
        return false;
    }
}
