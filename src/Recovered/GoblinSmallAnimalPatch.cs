using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorEmotionStates), "TryTriggerState", new Type[]
{
    typeof(string),
    typeof(double),
    typeof(long)
})]
public static class GoblinSmallAnimalPatch
{
    private const string StateCode = "aggressiveondamage";

    [HarmonyPrefix]
    public static void Prefix(EntityBehaviorEmotionStates __instance, string statecode, ref double rndValue, long sourceEntityId, EmotionState[] ___availableStates)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableGoblinSmallAnimalsFightBack || statecode != "aggressiveondamage" || !(rndValue > 0.0) || !(rndValue < 1.0))
        {
            return;
        }
        Entity entity = __instance.entity;
        if (MatchesCode(entity.Code, config.GoblinSmallAnimalCodes) && entity.World.GetEntityById(sourceEntityId) is EntityPlayer player && IsListedRace(player, config.GoblinSmallAnimalRaces))
        {
            EmotionState emotionState = FindState(___availableStates, statecode);
            if (emotionState != null)
            {
                rndValue = GoblinSmallAnimalRules.ScaledRoll(rndValue, emotionState.Chance, config.GoblinSmallAnimalChanceFactor, config.GoblinSmallAnimalChanceCap);
            }
        }
    }

    private static bool MatchesCode(AssetLocation? code, string[]? patterns)
    {
        if (code == null || patterns == null)
        {
            return false;
        }
        foreach (string text in patterns)
        {
            if (!string.IsNullOrEmpty(text) && WildcardUtil.Match(new AssetLocation(text), code))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsListedRace(EntityPlayer player, string[]? races)
    {
        PlayerRace playerRace = player.GetBehavior<PlayerRaceBehavior>()?.Race ?? PlayerRace.None;
        if (playerRace == PlayerRace.None || races == null)
        {
            return false;
        }
        string b = playerRace.ToString();
        for (int i = 0; i < races.Length; i++)
        {
            if (string.Equals(races[i], b, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static EmotionState? FindState(EmotionState[]? states, string statecode)
    {
        if (states == null)
        {
            return null;
        }
        foreach (EmotionState emotionState in states)
        {
            if (emotionState != null && emotionState.Code == statecode)
            {
                return emotionState;
            }
        }
        return null;
    }
}
