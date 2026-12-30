using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch]
public static class GoblinMushroomAimPatch
{
    private const string AimingSystemTypeName = "CombatOverhaul.RangedSystems.Aiming.ClientAimingSystem";

    private const string BowItemTypeName = "CombatOverhaul.Implementations.BowItem";

    private static readonly MethodInfo? Target = AccessTools.Method("CombatOverhaul.RangedSystems.Aiming.ClientAimingSystem:StartAiming");

    private static readonly Type? StatsType;

    private static readonly PropertyInfo? AimDrift;

    private static readonly PropertyInfo? AimTwitch;

    private static readonly Type? BowItemType;

    private static bool Prepare()
    {
        if (Target != null && AimDrift != null && AimTwitch != null && BowItemType != null)
        {
            return AccessTools.Field(Target.DeclaringType, "_clientApi")?.FieldType == typeof(ICoreClientAPI);
        }
        return false;
    }

    private static MethodBase? TargetMethod()
    {
        return Target;
    }

    private static PropertyInfo? Writable(Type? type, string name)
    {
        PropertyInfo propertyInfo = type?.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
        if (!(propertyInfo != null) || !(propertyInfo.PropertyType == typeof(float)) || !propertyInfo.CanRead || !propertyInfo.CanWrite)
        {
            return null;
        }
        return propertyInfo;
    }

    public static void Prefix(object stats, ICoreClientAPI ____clientApi)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entityPlayer = ____clientApi.World.Player?.Entity;
        if (entityPlayer == null || stats == null || config == null || !config.EnableGoblinMushrooms)
        {
            return;
        }
        double num = GoblinMushroomRules.SwayMultiplier(GoblinMushroom.GetPhase(entityPlayer), config.GoblinMushroomAimSwayMultiplier);
        if (!(num <= 1.0))
        {
            CollectibleObject collectibleObject = entityPlayer.RightHandItemSlot?.Itemstack?.Collectible;
            if (collectibleObject != null && BowItemType.IsInstanceOfType(collectibleObject))
            {
                AimDrift.SetValue(stats, (float)((double)(float)AimDrift.GetValue(stats) * num));
                AimTwitch.SetValue(stats, (float)((double)(float)AimTwitch.GetValue(stats) * num));
            }
        }
    }

    static GoblinMushroomAimPatch()
    {
        ParameterInfo[] array = Target?.GetParameters();
        StatsType = ((array != null && array.Length == 1) ? array[0].ParameterType : null);
        AimDrift = Writable(StatsType, "AimDrift");
        AimTwitch = Writable(StatsType, "AimTwitch");
        BowItemType = AccessTools.TypeByName("CombatOverhaul.Implementations.BowItem");
    }
}
