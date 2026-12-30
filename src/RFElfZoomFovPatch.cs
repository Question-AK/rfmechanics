using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.Client.NoObf;
using System;

namespace rfmechanics
{
    /// <summary>
    /// Read-modify-write FOV transpiler on ClientMain.Set3DProjection(float zfar, float fov),
    /// mirroring Spyglass 0.6.1's own Set3DProjection patch exactly (same anchor -- arg index 2
    /// is "fov" on this instance method -- same instruction sequence: Ldarg_2 / call / Starg_S)
    /// rather than inventing a different insertion point. Harmony chains transpilers targeting
    /// the same method sequentially, and two pure multiplications of the same parameter compose
    /// correctly regardless of application order (fov * spyglassMult * ourMult), so matching
    /// Spyglass's proven, pattern-independent splice keeps composition with it safe.
    /// </summary>
    [HarmonyPatch(typeof(ClientMain), nameof(ClientMain.Set3DProjection), new[] { typeof(float), typeof(float) })]
    public static class RFElfZoomFovPatch
    {
        private const string CombatOverhaulFovTypeName = "CombatOverhaul.Animations.FirstPersonAnimationsBehavior";

        private const string CombatOverhaulFovPropertyName = "CurrentFov";

        private const float RadiansToDegrees = 180f / (float)Math.PI;

        private static bool combatOverhaulResolved;

        private static Action<float>? setCombatOverhaulFov;

        private static bool combatOverhaulFovWritten;

        public static float AdjustFov(ClientMain game, float fov)
        {
            float currentFovMult = RFElfZoomBehavior.CurrentFovMult;
            SyncCombatOverhaulFov(game, fov, currentFovMult);
            return fov * currentFovMult;
        }

        private static void SyncCombatOverhaulFov(ClientMain game, float fov, float mult)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            bool flag = config != null && config.EnableElfZoomAimFix && Math.Abs(mult - 1f) > 0.0001f;
            if ((flag || combatOverhaulFovWritten) && !(Math.Abs(fov - game.MainCamera.Fov) > 0.0001f))
            {
                Action<float> action = ResolveCombatOverhaulSetter();
                if (action == null)
                {
                    combatOverhaulFovWritten = false;
                    return;
                }
                action(flag ? (fov * mult * (180f / (float)Math.PI)) : (fov * (180f / (float)Math.PI)));
                combatOverhaulFovWritten = flag;
            }
        }

        private static Action<float>? ResolveCombatOverhaulSetter()
        {
            if (combatOverhaulResolved)
            {
                return setCombatOverhaulFov;
            }
            combatOverhaulResolved = true;
            try
            {
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    Type type = assemblies[i].GetType("CombatOverhaul.Animations.FirstPersonAnimationsBehavior", throwOnError: false);
                    if (!(type == null))
                    {
                        PropertyInfo property = type.GetProperty("CurrentFov", BindingFlags.Static | BindingFlags.Public);
                        MethodInfo methodInfo = property?.SetMethod;
                        if (!(property == null) && !(property.PropertyType != typeof(float)) && !(methodInfo == null) && methodInfo.IsPublic)
                        {
                            setCombatOverhaulFov = (Action<float>)methodInfo.CreateDelegate(typeof(Action<float>));
                            RFMechanicsModSystem.Api?.Logger.Debug("[rfmechanics] Elf Zoom aim fix: writing zoomed fov to {0}.{1}.", "CombatOverhaul.Animations.FirstPersonAnimationsBehavior", "CurrentFov");
                            return setCombatOverhaulFov;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                RFMechanicsModSystem.Api?.Logger.Debug("[rfmechanics] Elf Zoom aim fix: Combat Overhaul lookup failed, skipping: {0}", ex.Message);
                return null;
            }
            RFMechanicsModSystem.Api?.Logger.Debug("[rfmechanics] Elf Zoom aim fix: Combat Overhaul fov property not found, skipping.");
            return null;
        }

        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>();
            list.Add(new CodeInstruction(OpCodes.Ldarg_0));
            list.Add(new CodeInstruction(OpCodes.Ldarg_2));
            list.Add(new CodeInstruction(OpCodes.Call, typeof(RFElfZoomFovPatch).GetMethod("AdjustFov", BindingFlags.Static | BindingFlags.Public)));
            list.Add(new CodeInstruction(OpCodes.Starg_S, 2));
            list.AddRange(instructions);
            return list;
        }
    }
}
