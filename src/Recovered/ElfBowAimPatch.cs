using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace rfmechanics;

[HarmonyPatch]
public static class ElfBowAimPatch
{
    private const string AimingSystemTypeName = "CombatOverhaul.RangedSystems.Aiming.ClientAimingSystem";

    private const string BowItemTypeName = "CombatOverhaul.Implementations.BowItem";

    private const float CoTiredDriftMult = 2f;

    private const float CoTiredTwitchMult = 4f;

    private static readonly MethodInfo? Target = AccessTools.Method("CombatOverhaul.RangedSystems.Aiming.ClientAimingSystem:StartAiming");

    private static readonly Type? StatsType;

    private static readonly PropertyInfo? AimDrift;

    private static readonly PropertyInfo? AimTwitch;

    private static readonly PropertyInfo? AccuracyOvertime;

    private static readonly Type? BowItemType;

    private static bool Prepare()
    {
        if (Target != null && AimDrift != null && AimTwitch != null && AccuracyOvertime != null && BowItemType != null)
        {
            return AccessTools.Field(Target.DeclaringType, "_clientApi")?.FieldType == typeof(ICoreClientAPI);
        }
        return false;
    }

    private static MethodBase? TargetMethod()
    {
        return Target;
    }

    private static PropertyInfo? Writable(Type? type, string name, Type propertyType)
    {
        PropertyInfo propertyInfo = type?.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
        if (!(propertyInfo != null) || !(propertyInfo.PropertyType == propertyType) || !propertyInfo.CanRead || !propertyInfo.CanWrite)
        {
            return null;
        }
        return propertyInfo;
    }

    private static bool IsBow(CollectibleObject? collectible)
    {
        if (collectible != null)
        {
            return BowItemType.IsInstanceOfType(collectible);
        }
        return false;
    }

    public static void Prefix(object stats, ICoreClientAPI ____clientApi)
    {
        EntityPlayer entityPlayer = ____clientApi.World.Player?.Entity;
        if (entityPlayer == null || stats == null)
        {
            return;
        }
        ITreeAttribute treeAttribute = entityPlayer.WatchedAttributes.GetTreeAttribute("rfmechanics:elfBowAim");
        if (treeAttribute == null || !IsBow(entityPlayer.RightHandItemSlot?.Itemstack?.Collectible))
        {
            return;
        }
        float blended = entityPlayer.Stats.GetBlended("steadyAim");
        float num = Math.Clamp(blended * blended, 0.25f, 4f);
        float humanDrift = (float)AimDrift.GetValue(stats);
        float humanTwitch = (float)AimTwitch.GetValue(stats);
        float num2 = treeAttribute.GetFloat("sway") * num;
        AimDrift.SetValue(stats, humanDrift * num2);
        AimTwitch.SetValue(stats, humanTwitch * num2);
        TimeSpan timeSpan = (TimeSpan)AccuracyOvertime.GetValue(stats);
        if (!(timeSpan <= TimeSpan.Zero))
        {
            TimeSpan timeSpan2 = TimeSpan.FromTicks((long)((double)timeSpan.Ticks * (double)treeAttribute.GetFloat("tireDelayMult")));
            AccuracyOvertime.SetValue(stats, timeSpan2);
            float tiredScale = treeAttribute.GetFloat("tiredSway") * num;
            ____clientApi.Event.RegisterCallback((float _) =>
            {
                AimDrift.SetValue(stats, humanDrift * tiredScale / 2f);
                AimTwitch.SetValue(stats, humanTwitch * tiredScale / 4f);
            }, (int)Math.Round(timeSpan2.TotalMilliseconds));
        }
    }

    static ElfBowAimPatch()
    {
        ParameterInfo[] array = Target?.GetParameters();
        StatsType = ((array != null && array.Length == 1) ? array[0].ParameterType : null);
        AimDrift = Writable(StatsType, "AimDrift", typeof(float));
        AimTwitch = Writable(StatsType, "AimTwitch", typeof(float));
        AccuracyOvertime = Writable(StatsType, "AccuracyOvertime", typeof(TimeSpan));
        BowItemType = AccessTools.TypeByName("CombatOverhaul.Implementations.BowItem");
    }
}
