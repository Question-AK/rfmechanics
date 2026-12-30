using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class DwarfSunThirstModSystem : ModSystem
{
    private const string ModId = "hydrateordiedrate";

    private const string HotBehaviorTypeName = "HydrateOrDiedrate.Hot_Weather.EntityBehaviorBodyTemperatureHot";

    private const string ThirstStat = "HoD:ThirstRateMul";

    private const string StatSource = "rf-dwarf-sun-thirst";

    private const string LogPrefix = "[rfmechanics] B3 Sun-thirst: ";

    private const int TickMs = 1000;

    private ICoreServerAPI? sapi;

    private long tickId;

    private readonly Dictionary<long, EntityPlayer> applied = new Dictionary<long, EntityPlayer>();

    private Type? boundType;

    private MethodInfo? thirstRate;

    private PropertyInfo? hasShade;

    private PropertyInfo? hasLowSunlight;

    private bool bindFailureLogged;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        if (!api.ModLoader.IsModEnabled("hydrateordiedrate"))
        {
            api.Logger.Notification("[rfmechanics] B3 Sun-thirst: hydrateordiedrate not loaded, skipped");
        }
        else
        {
            tickId = api.Event.RegisterGameTickListener(Tick, 1000);
        }
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            EntityPlayer entity = allOnlinePlayers[i].Entity;
            if (entity == null || !RaceFeedbackModSystem.HasBehaviorState(entity))
            {
                continue;
            }
            int num;
            if (config.EnableDwarfSunThirst && entity.Alive)
            {
                PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
                if (behavior != null && behavior.Race == PlayerRace.Dwarf)
                {
                    num = (InHotOpenSun(entity) ? 1 : 0);
                    goto IL_0075;
                }
            }
            num = 0;
            goto IL_0075;
            IL_0075:
            bool flag = (byte)num != 0;
            bool flag2 = applied.TryGetValue(entity.EntityId, out EntityPlayer value) && value == entity;
            if (flag != flag2)
            {
                if (flag)
                {
                    entity.Stats.Set("HoD:ThirstRateMul", "rf-dwarf-sun-thirst", (float)(config.DwarfSunThirstFactor - 1.0));
                    applied[entity.EntityId] = entity;
                }
                else
                {
                    entity.Stats.Remove("HoD:ThirstRateMul", "rf-dwarf-sun-thirst");
                    applied.Remove(entity.EntityId);
                }
            }
        }
    }

    private bool InHotOpenSun(EntityPlayer player)
    {
        EntityBehavior entityBehavior = player.SidedProperties?.Behaviors.FirstOrDefault((EntityBehavior b) => b.GetType().FullName == "HydrateOrDiedrate.Hot_Weather.EntityBehaviorBodyTemperatureHot");
        if (entityBehavior == null || !TryBind(entityBehavior.GetType()))
        {
            return false;
        }
        float num = (float)thirstRate.Invoke(entityBehavior, new object[1] { 0f });
        if ((float)thirstRate.Invoke(entityBehavior, new object[1] { num }) > num)
        {
            object value = hasShade.GetValue(entityBehavior);
            if (value is bool && !(bool)value)
            {
                value = hasLowSunlight.GetValue(entityBehavior);
                if (value is bool)
                {
                    return !(bool)value;
                }
                return false;
            }
        }
        return false;
    }

    private bool TryBind(Type type)
    {
        if (type == boundType)
        {
            return true;
        }
        MethodInfo method = type.GetMethod("OnThirstRateCalculate", BindingFlags.Instance | BindingFlags.Public, null, new Type[1] { typeof(float) }, null);
        PropertyInfo property = type.GetProperty("HasShadeCoolingBonus", BindingFlags.Instance | BindingFlags.Public);
        PropertyInfo property2 = type.GetProperty("HasLowSunlightCoolingBonus", BindingFlags.Instance | BindingFlags.Public);
        if (method?.ReturnType != typeof(float) || property?.PropertyType != typeof(bool) || property2?.PropertyType != typeof(bool))
        {
            if (!bindFailureLogged)
            {
                bindFailureLogged = true;
                sapi?.Logger.Warning("[rfmechanics] B3 Sun-thirst: fallback, HoD hot/shade state not readable");
            }
            return false;
        }
        thirstRate = method;
        hasShade = property;
        hasLowSunlight = property2;
        boundType = type;
        return true;
    }

    public override void Dispose()
    {
        sapi?.Event.UnregisterGameTickListener(tickId);
        base.Dispose();
    }
}
