using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorControlledPhysics), "HandleSneaking")]
public static class GoblinClamberStepDownPatch
{
    private static readonly FieldInfo? CollisionTesterField = AccessTools.Field(typeof(PhysicsBehaviorBase), "collisionTester");

    private static bool Prepare()
    {
        if (CollisionTesterField != null && AccessTools.Field(typeof(EntityBehaviorControlledPhysics), "newPos") != null)
        {
            return AccessTools.Field(typeof(EntityBehaviorControlledPhysics), "sneakTestCollisionbox") != null;
        }
        return false;
    }

    public static bool Prefix(EntityBehaviorControlledPhysics __instance, EntityPos pos, EntityControls controls, float dt, Vec3d ___newPos, Cuboidf ___sneakTestCollisionbox)
    {
        Entity entity = __instance.entity;
        if (!(entity is EntityPlayer) || !(entity.Api is ICoreClientAPI coreClientAPI) || coreClientAPI.World.Player?.Entity != entity)
        {
            return true;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !GoblinClamberStepDownRules.ShouldRelax(controls.Sneak, config.EnableGoblinClamberStepDown, config.EnableGoblinClamberStance, GoblinClamberStance.IsActive(entity), entity.OnGround, pos.Motion.Y))
        {
            return true;
        }
        if (!RaceTraits.HasTrait(coreClientAPI.World.Player, config.GoblinTraitCode))
        {
            return true;
        }
        if (!(CollisionTesterField.GetValue(null) is CachingCollisionTester cachingCollisionTester))
        {
            return true;
        }
        IBlockAccessor blockAccessor = entity.World.BlockAccessor;
        double num = GlobalConstants.GravityPerSecond * dt;
        if (!cachingCollisionTester.IsColliding(blockAccessor, ___sneakTestCollisionbox, new Vec3d(pos.X, pos.InternalY - num, pos.Z)))
        {
            return false;
        }
        BlockPos pos2 = new BlockPos((int)pos.X, (int)pos.Y - 1, (int)pos.Z, pos.Dimension);
        bool flag = blockAccessor.GetBlock(pos2).IsClimbable(pos2);
        int goblinClamberStepDownMinDrop = config.GoblinClamberStepDownMinDrop;
        double y = ___newPos.Y - num + (double)pos.DimensionYAdjustment;
        bool flag2 = OverDrop(cachingCollisionTester, blockAccessor, ___sneakTestCollisionbox, ___newPos.X, y, pos.Z, goblinClamberStepDownMinDrop);
        bool flag3 = OverDrop(cachingCollisionTester, blockAccessor, ___sneakTestCollisionbox, pos.X, y, ___newPos.Z, goblinClamberStepDownMinDrop);
        if (!flag2 && !flag3 && ___newPos.X != pos.X && ___newPos.Z != pos.Z && OverDrop(cachingCollisionTester, blockAccessor, ___sneakTestCollisionbox, ___newPos.X, y, ___newPos.Z, goblinClamberStepDownMinDrop))
        {
            flag2 = (flag3 = true);
        }
        if (flag2)
        {
            ___newPos.X = (flag ? (___newPos.X + (pos.X - ___newPos.X) / 10.0) : pos.X);
        }
        if (flag3)
        {
            ___newPos.Z = (flag ? (___newPos.Z + (pos.Z - ___newPos.Z) / 10.0) : pos.Z);
        }
        return false;
    }

    private static bool OverDrop(CachingCollisionTester tester, IBlockAccessor blocks, Cuboidf box, double x, double y, double z, int minDrop)
    {
        Vec3d at = new Vec3d(x, y, z);
        if (tester.IsColliding(blocks, box, at))
        {
            return false;
        }
        return GoblinClamberStepDownRules.DropAtLeast(minDrop, (int k) => tester.IsColliding(blocks, box, at.Set(x, y - (double)k, z)));
    }
}
