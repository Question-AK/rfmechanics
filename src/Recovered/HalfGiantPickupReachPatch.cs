using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorCollectEntities), "OnGameTick")]
public static class HalfGiantPickupReachPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityBehaviorCollectEntities __instance, float deltaTime, ref int ___waitTicks, ref int ___lastCollectedEntityIndex, ref float ___unconsumedDeltaTime, float ___itemsPerSecond)
    {
        Entity entity = __instance.entity;
        if (entity.World.Side != EnumAppSide.Server)
        {
            return true;
        }
        PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
        if (behavior == null || behavior.Race != PlayerRace.HalfGiant)
        {
            return true;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        float num = ((config != null) ? ((float)config.HalfGiantPickupVerticalRadius) : 2.5f);
        if (num <= 1.5f)
        {
            return true;
        }
        if (entity.State != EnumEntityState.Active || !entity.Alive)
        {
            return false;
        }
        IPlayer player = (entity as EntityPlayer)?.Player;
        if (player is IServerPlayer { ItemCollectMode: 1 } && entity is EntityAgent entityAgent && !entityAgent.Controls.Sneak)
        {
            return false;
        }
        if (entity.IsActivityRunning("invulnerable"))
        {
            ___waitTicks = 3;
            return false;
        }
        if (___waitTicks-- > 0 || (player != null && player.WorldData.CurrentGameMode == EnumGameMode.Spectator))
        {
            return false;
        }
        Vec3d position = new Vec3d(entity.Pos.X, entity.Pos.InternalY + (double)entity.SelectionBox.Y1 + (double)(entity.SelectionBox.Y2 / 2f), entity.Pos.Z);
        Entity[] entitiesAround = entity.World.GetEntitiesAround(position, 1.5f, num, (Entity e) => e.CanCollect(entity));
        if (entitiesAround.Length == 0)
        {
            ___unconsumedDeltaTime = 0f;
            return false;
        }
        float num2 = Math.Min(1f, deltaTime + ___unconsumedDeltaTime);
        while (num2 - 1f / ___itemsPerSecond > 0f)
        {
            Entity entity2 = null;
            int num3 = 0;
            for (num3 = 0; num3 < entitiesAround.Length; num3++)
            {
                if (entitiesAround[num3] != null && num3 >= ___lastCollectedEntityIndex)
                {
                    entity2 = entitiesAround[num3];
                    break;
                }
            }
            if (entity2 == null)
            {
                entity2 = entitiesAround[0];
                num3 = 0;
            }
            if (entity2 == null)
            {
                return false;
            }
            if (!__instance.OnFoundCollectible(entity2))
            {
                ___lastCollectedEntityIndex = (___lastCollectedEntityIndex + 1) % entitiesAround.Length;
            }
            else
            {
                entitiesAround[num3] = null;
            }
            num2 -= 1f / ___itemsPerSecond;
        }
        ___unconsumedDeltaTime = num2;
        return false;
    }
}
