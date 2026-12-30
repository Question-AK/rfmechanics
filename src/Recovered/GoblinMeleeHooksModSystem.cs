using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GoblinMeleeHooksModSystem : ModSystem
{
    private const string CombatModId = "overhaulliblegacycompat";

    private const string CombatSystemName = "CombatOverhaul.CombatOverhaulSystem";

    private const string LogPrefix = "[rfmechanics] Goblin melee hook: ";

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
            api.Logger.Notification("[rfmechanics] Goblin melee hook: overhaulliblegacycompat not loaded, Goblin melee features that need it are off");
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
            MethodInfo method = typeof(GoblinMeleeHooksModSystem).GetMethod("OnDealMeleeDamage", BindingFlags.Static | BindingFlags.NonPublic);
            if (meleeEvent?.EventHandlerType == null || method == null)
            {
                sapi.Logger.Warning("[rfmechanics] Goblin melee hook: CombatOverhaul ServerMeleeSystem.OnDealMeleeDamage not found (version mismatch), Goblin melee features are off");
                return;
            }
            bound = Delegate.CreateDelegate(meleeEvent.EventHandlerType, method);
            meleeEvent.AddEventHandler(meleeSystem, bound);
            sapi.Logger.Notification("[rfmechanics] Goblin melee hook: subscribed to CombatOverhaul OnDealMeleeDamage");
        }
    }

    private static void OnDealMeleeDamage(Entity target, DamageSource damageSource, ItemSlot? slot, ref float damage)
    {
        if (damageSource.GetCauseEntity() is EntityPlayer entityPlayer)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null && GoblinScoutingPatch.IsGoblin(entityPlayer, config))
            {
                GoblinMeleeHooks.Raise(entityPlayer, target, damageSource, slot, ref damage);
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
