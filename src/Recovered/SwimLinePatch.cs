using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorControlledPhysics), "ApplyTests")]
public static class SwimLinePatch
{
    private static readonly ConditionalWeakTable<EntityPlayer, StrongBox<double>> swimEyeRestore = new ConditionalWeakTable<EntityPlayer, StrongBox<double>>();

    [HarmonyPostfix]
    public static void Postfix(EntityBehaviorControlledPhysics __instance, EntityPos pos)
    {
        if (!(__instance.Entity is EntityPlayer entityPlayer))
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !HalfGiantWater.Applies(entityPlayer, config))
        {
            if (swimEyeRestore.TryGetValue(entityPlayer, out StrongBox<double> value))
            {
                entityPlayer.Properties.SwimmingEyeHeight = value.Value;
                swimEyeRestore.Remove(entityPlayer);
            }
        }
        else
        {
            swimEyeRestore.GetValue(entityPlayer, (EntityPlayer p) => new StrongBox<double>(p.Properties.SwimmingEyeHeight));
            entityPlayer.Properties.SwimmingEyeHeight = entityPlayer.LocalEyePos.Y;
        }
        if (config == null || !entityPlayer.Swimming)
        {
            return;
        }
        double? num = SwimLine.For(entityPlayer, config);
        if (num.HasValue)
        {
            double valueOrDefault = num.GetValueOrDefault();
            int x = (int)(pos.X + (double)(entityPlayer.CollisionBox.X2 - entityPlayer.OriginCollisionBox.X2));
            int y = (int)(pos.InternalY + valueOrDefault);
            int z = (int)(pos.Z + (double)(entityPlayer.CollisionBox.Z2 - entityPlayer.OriginCollisionBox.Z2));
            if (!entityPlayer.World.BlockAccessor.GetBlockRaw(x, y, z, 2).IsLiquid())
            {
                entityPlayer.Swimming = false;
            }
        }
    }
}
