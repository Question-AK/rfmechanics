using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class PlayerModelCodeGuard : ModSystem
{
    private const string ModId = "playermodellib";

    private const string HarmonyId = "rfmechanics.modelcodeguard";

    private const string LogPrefix = "[rfmechanics] Model code guard: ";

    private static ICoreServerAPI? sapi;

    private static PropertyInfo? pmlModelCode;

    private static PropertyInfo? pmlCustomModels;

    private static PropertyInfo? pmlEnabled;

    private static PropertyInfo? pmlDefaultModelCode;

    private Harmony? harmony;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        if (!api.ModLoader.IsModEnabled("playermodellib"))
        {
            return;
        }
        try
        {
            Type type = AccessTools.TypeByName("PlayerModelLib.CustomModelsSystem");
            MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, "HandleChangePlayerModelPacket"));
            if (methodInfo == null)
            {
                api.Logger.Warning("[rfmechanics] Model code guard: PlayerModelLib.CustomModelsSystem.HandleChangePlayerModelPacket not found, skipped");
                return;
            }
            harmony = new Harmony("rfmechanics.modelcodeguard");
            harmony.Patch(methodInfo, new HarmonyMethod(typeof(PlayerModelCodeGuard), "HandleChangePlayerModelPacketPrefix"));
        }
        catch (Exception ex)
        {
            harmony = null;
            api.Logger.Warning("[rfmechanics] Model code guard: could not patch PlayerModelLib HandleChangePlayerModelPacket ({0}: {1}); guard off, model changes allowed", ex.GetType().Name, ex.Message);
            return;
        }
        sapi = api;
        api.Logger.Notification("[rfmechanics] Model code guard: patched PlayerModelLib HandleChangePlayerModelPacket");
    }

    private static bool HandleChangePlayerModelPacketPrefix(object __instance, IPlayer player, object packet)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableModelCodeGuard)
        {
            return true;
        }
        string text = null;
        try
        {
            text = PlayerRaceBehavior.Property(ref pmlModelCode, packet.GetType(), "ModelCode")?.GetValue(packet) as string;
            if (text == null)
            {
                return FailOpen(player, text, "ChangePlayerModelPacket.ModelCode");
            }
            if (!(PlayerRaceBehavior.Property(ref pmlCustomModels, __instance.GetType(), "CustomModels")?.GetValue(__instance) is IDictionary dictionary))
            {
                return FailOpen(player, text, "CustomModelsSystem.CustomModels");
            }
            if (dictionary.Contains(text))
            {
                object obj = dictionary[text];
                if (obj == null)
                {
                    return FailOpen(player, text, "CustomModels entry");
                }
                object obj2 = PlayerRaceBehavior.Property(ref pmlEnabled, obj.GetType(), "Enabled")?.GetValue(obj);
                if (!(obj2 is bool))
                {
                    return FailOpen(player, text, "CustomModelData.Enabled");
                }
                if ((bool)obj2)
                {
                    return true;
                }
                if ((player.Entity?.WatchedAttributes?.GetStringArray("extraCustomModels", Array.Empty<string>()) ?? Array.Empty<string>()).Contains(text))
                {
                    return true;
                }
                if (!(PlayerRaceBehavior.Property(ref pmlDefaultModelCode, __instance.GetType(), "DefaultModelCode")?.GetValue(__instance) is string text2))
                {
                    return FailOpen(player, text, "CustomModelsSystem.DefaultModelCode");
                }
                if (text2 == text)
                {
                    return true;
                }
            }
            sapi?.Logger.Warning("[rfmechanics] Model code guard: refused model '{0}' for {1}; skinModel and extraTraits kept", text, player?.PlayerName);
            return false;
        }
        catch (Exception ex)
        {
            return FailOpen(player, text, ex.GetType().Name + ": " + ex.Message);
        }
    }

    private static bool FailOpen(IPlayer? player, string? code, string cause)
    {
        sapi?.Logger.Warning("[rfmechanics] Model code guard: could not check model '{0}' for {1} ({2}); change allowed", code ?? "<null>", player?.PlayerName, cause);
        return true;
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll("rfmechanics.modelcodeguard");
        harmony = null;
        sapi = null;
        base.Dispose();
    }
}
