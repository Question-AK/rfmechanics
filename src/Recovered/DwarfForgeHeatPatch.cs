using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class DwarfForgeHeatPatch : ModSystem
{
    private const string ModId = "warmweathereffects";

    private const string HarmonyId = "rfmechanics.dwarfforgeheat";

    private const string LogPrefix = "[rfmechanics] H1 Forge heat: ";

    private static string[] sources = Array.Empty<string>();

    private static double factor = 1.0;

    private static string dwarfTraitCode = "";

    private Harmony? harmony;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableDwarfForgeHeat)
        {
            return;
        }
        if (!api.ModLoader.IsModEnabled("warmweathereffects"))
        {
            api.Logger.Notification("[rfmechanics] H1 Forge heat: warmweathereffects not loaded, skipped");
            return;
        }
        sources = config.DwarfForgeHeatSources ?? Array.Empty<string>();
        factor = DwarfForgeHeatRules.Clamp01(config.DwarfForgeHeatFactor);
        dwarfTraitCode = config.DwarfTraitCode;
        harmony = new Harmony("rfmechanics.dwarfforgeheat");
        harmony.Patch(AccessTools.Method(typeof(BlockBehaviorHeatSource), "GetHeatStrength"), null, new HarmonyMethod(typeof(DwarfForgeHeatPatch), "JsonStrengthPostfix"));
        HashSet<RuntimeMethodHandle> hashSet = new HashSet<RuntimeMethodHandle>();
        string[] array = sources;
        foreach (string text in array)
        {
            Type type = (string.IsNullOrEmpty(text) ? null : AccessTools.TypeByName(text));
            if (type == null)
            {
                api.Logger.Warning("[rfmechanics] H1 Forge heat: DwarfForgeHeatSources entry '{0}' matches no loaded class", text);
            }
            else if (!(type == typeof(BlockBehaviorHeatSource)) && !type.IsInterface && typeof(IHeatSource).IsAssignableFrom(type))
            {
                MethodInfo methodInfo = type.GetInterfaceMap(typeof(IHeatSource)).TargetMethods[0];
                if (hashSet.Add(methodInfo.MethodHandle))
                {
                    harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(DwarfForgeHeatPatch), "HeatSourcePostfix"));
                }
            }
        }
        api.Logger.Notification("[rfmechanics] H1 Forge heat: patched GetHeatStrength on BlockBehaviorHeatSource and {0} listed class(es), factor {1}", hashSet.Count, factor);
    }

    private static void JsonStrengthPostfix(BlockBehaviorHeatSource __instance, IWorldAccessor world, BlockPos heatSourcePos, BlockPos heatReceiverPos, ref float __result)
    {
        BlockEntity blockEntity = ((__instance.block.EntityClass == null) ? null : world.BlockAccessor.GetBlockEntity(heatSourcePos));
        if (!(blockEntity is IHeatSource))
        {
            Scale(world, heatReceiverPos, blockEntity?.GetType().Name ?? __instance.block.GetType().Name, ref __result);
        }
    }

    private static void HeatSourcePostfix(object __instance, IWorldAccessor __0, BlockPos __2, ref float __result)
    {
        Scale(__0, __2, __instance.GetType().Name, ref __result);
    }

    private static void Scale(IWorldAccessor world, BlockPos? receiver, string className, ref float strength)
    {
        if (!(strength <= 0f) && !(receiver == null) && world.Side == EnumAppSide.Server)
        {
            double num = DwarfForgeHeatRules.Factor(className, sources, factor);
            if (!(num >= 1.0) && LoneDwarfAt(world, receiver))
            {
                strength *= (float)num;
            }
        }
    }

    private static bool LoneDwarfAt(IWorldAccessor world, BlockPos receiver)
    {
        IPlayer player = null;
        IPlayer[] allOnlinePlayers = world.AllOnlinePlayers;
        foreach (IPlayer player2 in allOnlinePlayers)
        {
            if (player2.Entity != null && player2.Entity.Pos.AsBlockPos.Equals(receiver))
            {
                if (player != null)
                {
                    return false;
                }
                player = player2;
            }
        }
        if (player != null)
        {
            return RaceTraits.HasTrait(player, dwarfTraitCode);
        }
        return false;
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll("rfmechanics.dwarfforgeheat");
        harmony = null;
        base.Dispose();
    }
}
