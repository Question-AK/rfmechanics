using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace rfmechanics;

public sealed class GoblinDodgeRaceGate : ModSystem
{
    private const string ModId = "dodgemaster";

    private const string HarmonyId = "rfmechanics.goblindodgerace";

    private const string LogPrefix = "[rfmechanics] Goblin dodge race gate: ";

    private static ICoreClientAPI? capi;

    private Harmony? harmony;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        if (!api.ModLoader.IsModEnabled("dodgemaster"))
        {
            api.Logger.Notification("[rfmechanics] Goblin dodge race gate: DodgeMaster not loaded, skipped");
            return;
        }
        Type type = AccessTools.TypeByName("DodgeMaster.DodgeMasterMod");
        MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, "CanDodge"));
        if (methodInfo == null)
        {
            api.Logger.Warning("[rfmechanics] Goblin dodge race gate: DodgeMaster.DodgeMasterMod.CanDodge not found, skipped");
            return;
        }
        capi = api;
        harmony = new Harmony("rfmechanics.goblindodgerace");
        harmony.Patch(methodInfo, new HarmonyMethod(typeof(GoblinDodgeRaceGate), "CanDodgePrefix"));
        api.Logger.Notification("[rfmechanics] Goblin dodge race gate: patched DodgeMaster CanDodge");
    }

    private static bool CanDodgePrefix(ref bool __result)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null)
        {
            return true;
        }
        PlayerRace valueOrDefault = (capi?.World?.Player?.Entity?.GetBehavior<PlayerRaceBehavior>()?.Race).GetValueOrDefault();
        string raceCode = ((valueOrDefault == PlayerRace.None) ? null : valueOrDefault.ToString());
        if (GoblinDodgeRules.Allowed(config.EnableGoblinDodgeRaceGate, raceCode, config.GoblinDodgeRaces))
        {
            return true;
        }
        __result = false;
        return false;
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll("rfmechanics.goblindodgerace");
        harmony = null;
        capi = null;
        base.Dispose();
    }
}
