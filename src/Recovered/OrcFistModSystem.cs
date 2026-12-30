using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class OrcFistModSystem : ModSystem
{
    private const string CombatModId = "overhaulliblegacycompat";

    private const string CombatSystemName = "CombatOverhaul.CombatOverhaulSystem";

    private const string LogPrefix = "[rfmechanics] Orc two-handed push: ";

    private ICoreServerAPI? sapi;

    private object? meleeSystem;

    private EventInfo? meleeEvent;

    private Delegate? bound;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        if (!api.ModLoader.IsModEnabled("overhaulliblegacycompat"))
        {
            api.Logger.Notification("[rfmechanics] Orc two-handed push: overhaulliblegacycompat not loaded, two-handed push is off");
        }
        else
        {
            api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, Bind);
        }
    }

    private void Bind()
    {
        if (sapi != null)
        {
            object modSystem = sapi.ModLoader.GetModSystem("CombatOverhaul.CombatOverhaulSystem");
            meleeSystem = modSystem?.GetType().GetProperty("ServerMeleeSystem")?.GetValue(modSystem);
            meleeEvent = meleeSystem?.GetType().GetEvent("OnDealMeleeDamage");
            MethodInfo method = typeof(OrcFistModSystem).GetMethod("OnDealMeleeDamage", BindingFlags.Static | BindingFlags.NonPublic);
            if (meleeEvent?.EventHandlerType == null || method == null)
            {
                sapi.Logger.Warning("[rfmechanics] Orc two-handed push: CombatOverhaul ServerMeleeSystem.OnDealMeleeDamage not found (version mismatch), two-handed push is off");
                return;
            }
            bound = Delegate.CreateDelegate(meleeEvent.EventHandlerType, method);
            meleeEvent.AddEventHandler(meleeSystem, bound);
        }
    }

    private static void OnDealMeleeDamage(Entity target, DamageSource damageSource, ItemSlot? slot, ref float damage)
    {
        if (!(damageSource.GetCauseEntity() is EntityPlayer entityPlayer))
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableOrcFists && OrcFists.IsOrc(entityPlayer, config))
        {
            bool twoHandedStance = OrcFists.HasTwoHandedStance(slot?.Itemstack);
            if (OrcFistRules.AddsKnockback(OrcFists.Band(entityPlayer, config), fist: false, twoHandedStance, entityPlayer.LeftHandItemSlot?.Empty ?? true))
            {
                damageSource.KnockbackStrength = (float)OrcFistRules.Knockback(damageSource.KnockbackStrength, config.OrcBulkyKnockback);
            }
        }
    }

    public override void Dispose()
    {
        if (meleeEvent != null && (object)bound != null)
        {
            meleeEvent.RemoveEventHandler(meleeSystem, bound);
        }
        bound = null;
        base.Dispose();
    }
}
