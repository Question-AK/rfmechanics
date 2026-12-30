using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class GoblinThrownCoatModSystem : ModSystem
{
    private const string CombatModId = "overhaulliblegacycompat";

    private const string CombatSystemName = "CombatOverhaul.CombatOverhaulSystem";

    private const string LogPrefix = "[rfmechanics] Goblin thrown coat: ";

    private static PropertyInfo? targetProp;

    private static PropertyInfo? sourceProp;

    private static PropertyInfo? projectileStackProp;

    private static PropertyInfo? damageReceivedProp;

    private ICoreServerAPI? sapi;

    private object? projectileSystem;

    private EventInfo? resolvedEvent;

    private Delegate? bound;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        if (api.ModLoader.IsModEnabled("overhaulliblegacycompat"))
        {
            api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, Bind);
        }
    }

    private void Bind()
    {
        if (sapi != null)
        {
            object modSystem = sapi.ModLoader.GetModSystem("CombatOverhaul.CombatOverhaulSystem");
            projectileSystem = modSystem?.GetType().GetProperty("ServerProjectileSystem")?.GetValue(modSystem);
            resolvedEvent = projectileSystem?.GetType().GetEvent("OnRangedDamageResolved");
            ParameterInfo[] array = resolvedEvent?.EventHandlerType?.GetMethod("Invoke")?.GetParameters();
            Type obj = ((array != null && array.Length == 1) ? array[0].ParameterType : null);
            targetProp = obj?.GetProperty("Target");
            sourceProp = obj?.GetProperty("DamageSource");
            projectileStackProp = obj?.GetProperty("ProjectileStack");
            damageReceivedProp = obj?.GetProperty("DamageReceived");
            MethodInfo method = typeof(GoblinThrownCoatModSystem).GetMethod("OnRangedDamageResolved", BindingFlags.Static | BindingFlags.NonPublic);
            if (resolvedEvent?.EventHandlerType == null || method == null || targetProp == null || sourceProp == null || projectileStackProp == null || damageReceivedProp == null)
            {
                sapi.Logger.Warning("[rfmechanics] Goblin thrown coat: CombatOverhaul ServerProjectileSystem.OnRangedDamageResolved not found (version mismatch), thrown coat is off");
                return;
            }
            bound = Delegate.CreateDelegate(resolvedEvent.EventHandlerType, method);
            resolvedEvent.AddEventHandler(projectileSystem, bound);
            sapi.Logger.Notification("[rfmechanics] Goblin thrown coat: subscribed to CombatOverhaul OnRangedDamageResolved");
        }
    }

    private static void OnRangedDamageResolved(object args)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null && targetProp.GetValue(args) is Entity entity && sourceProp.GetValue(args) is DamageSource damageSource && damageSource.GetCauseEntity() is EntityPlayer entityPlayer && GoblinScoutingPatch.IsGoblin(entityPlayer, config) && projectileStackProp.GetValue(args) is ItemStack stack && entity.GetBehavior<EntityBehaviorHealth>() != null)
        {
            object value = damageReceivedProp.GetValue(args);
            bool damaged = value is bool && (bool)value;
            if (GoblinThrownCoatRules.Marks(config.EnableGoblinThrownCoat && config.EnableGoblinFester, damaged, GoblinWeaponCoat.HitsLeft(stack)) && GoblinWeaponCoat.TryConsumeHit(entityPlayer, stack))
            {
                GoblinFester.Mark(entity, GoblinFesterRules.MarkSeconds(dropStrikeOnPlayer: false, config.GoblinFesterSeconds, config.GoblinFesterDropStrikeSeconds), config);
            }
        }
    }

    public override void Dispose()
    {
        if (resolvedEvent != null && (object)bound != null)
        {
            resolvedEvent.RemoveEventHandler(projectileSystem, bound);
        }
        bound = null;
        base.Dispose();
    }
}
