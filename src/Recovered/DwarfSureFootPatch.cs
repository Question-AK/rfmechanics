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
public static class DwarfSureFootPatch
{
    private static readonly FieldInfo? CollisionTesterField = AccessTools.Field(typeof(PhysicsBehaviorBase), "collisionTester");

    private static ICoreClientAPI? cachedApi;

    private static DwarfStonebraceModSystem? stonebrace;

    private static bool Prepare()
    {
        if (CollisionTesterField != null && AccessTools.Field(typeof(EntityBehaviorControlledPhysics), "newPos") != null)
        {
            return AccessTools.Field(typeof(EntityBehaviorControlledPhysics), "sneakTestCollisionbox") != null;
        }
        return false;
    }

    public static void Prefix(EntityBehaviorControlledPhysics __instance, EntityPos pos, EntityControls controls, float dt, Vec3d ___newPos, Cuboidf ___sneakTestCollisionbox)
    {
        Entity entity = __instance.entity;
        if (!(entity is EntityPlayer) || !(entity.Api is ICoreClientAPI coreClientAPI) || coreClientAPI.World.Player?.Entity != entity)
        {
            return;
        }
        if (coreClientAPI != cachedApi)
        {
            cachedApi = coreClientAPI;
            stonebrace = coreClientAPI.ModLoader.GetModSystem<DwarfStonebraceModSystem>();
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !DwarfSureFootRules.ShouldClamp(controls.Sneak, config.EnableDwarfSureFoot, stonebrace?.ClientStanceActive ?? false, entity.OnGround, pos.Motion.Y) || !(CollisionTesterField.GetValue(null) is CachingCollisionTester cachingCollisionTester))
        {
            return;
        }
        IBlockAccessor blockAccessor = entity.World.BlockAccessor;
        double num = GlobalConstants.GravityPerSecond * dt;
        if (cachingCollisionTester.IsColliding(blockAccessor, ___sneakTestCollisionbox, new Vec3d(pos.X, pos.InternalY - num, pos.Z)))
        {
            BlockPos pos2 = new BlockPos((int)pos.X, (int)pos.Y - 1, (int)pos.Z, pos.Dimension);
            bool flag = blockAccessor.GetBlock(pos2).IsClimbable(pos2);
            int dwarfSureFootMinDrop = config.DwarfSureFootMinDrop;
            double y = ___newPos.Y - num + (double)pos.DimensionYAdjustment;
            if (OverDrop(cachingCollisionTester, blockAccessor, ___sneakTestCollisionbox, ___newPos.X, y, pos.Z, dwarfSureFootMinDrop))
            {
                ___newPos.X = (flag ? (___newPos.X + (pos.X - ___newPos.X) / 10.0) : pos.X);
            }
            if (OverDrop(cachingCollisionTester, blockAccessor, ___sneakTestCollisionbox, pos.X, y, ___newPos.Z, dwarfSureFootMinDrop))
            {
                ___newPos.Z = (flag ? (___newPos.Z + (pos.Z - ___newPos.Z) / 10.0) : pos.Z);
            }
        }
    }

    private static bool OverDrop(CachingCollisionTester tester, IBlockAccessor blocks, Cuboidf box, double x, double y, double z, int minDrop)
    {
        Vec3d at = new Vec3d(x, y, z);
        if (tester.IsColliding(blocks, box, at))
        {
            return false;
        }
        return DwarfSureFootRules.DropAtLeast(minDrop, (int k) => tester.IsColliding(blocks, box, at.Set(x, y - (double)k, z)));
    }
}
