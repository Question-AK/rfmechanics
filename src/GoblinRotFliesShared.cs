using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics
{
    /// <summary>
    /// Discovers server-published auras for the combined renderer. The client need not reconstruct
    /// another player's race or have access to their inventory/CharacterSystem state.
    /// </summary>
    internal static class GoblinRotFliesShared
    {
        /// <summary>
        /// Every nearby player with an active server aura, plus self even if the client spatial
        /// index excludes its own player. More Bugs' inventory scanning is deliberately unrelated.
        /// </summary>
        internal static List<EntityPlayer> GetNearbyGoblins(ICoreClientAPI capi, RFMechanicsConfig cfg, bool chargesOnly = false)
        {
            List<EntityPlayer> list = new List<EntityPlayer>();
            EntityPlayer self = capi.World.Player?.Entity;
            if (self == null)
            {
                return list;
            }
            Entity[] array = Nearby(capi, cfg, self, (Entity e) => e is EntityPlayer);
            for (int num = 0; num < array.Length; num++)
            {
                EntityPlayer entityPlayer = (EntityPlayer)array[num];
                if (entityPlayer.Pos.Dimension == self.Pos.Dimension && HasVisual(entityPlayer, cfg, chargesOnly))
                {
                    list.Add(entityPlayer);
                }
            }
            if (HasVisual(self, cfg, chargesOnly) && !list.Exists((EntityPlayer p) => p.EntityId == self.EntityId))
            {
                list.Add(self);
            }
            return list;
        }

        internal static List<EntityPlayer> GetCoatedPlayers(ICoreClientAPI capi, RFMechanicsConfig cfg)
        {
            List<EntityPlayer> list = new List<EntityPlayer>();
            EntityPlayer self = capi.World.Player?.Entity;
            if (self == null)
            {
                return list;
            }
            Entity[] array = Nearby(capi, cfg, self, (Entity e) => e is EntityPlayer);
            foreach (Entity entity in array)
            {
                if (entity.Pos.Dimension == self.Pos.Dimension && IsCoated(entity, cfg))
                {
                    list.Add((EntityPlayer)entity);
                }
            }
            if (IsCoated(self, cfg) && !list.Exists((EntityPlayer p) => p.EntityId == self.EntityId))
            {
                list.Add(self);
            }
            return list;
        }

        internal static List<Entity> GetFesterMarked(ICoreClientAPI capi, RFMechanicsConfig cfg)
        {
            List<Entity> list = new List<Entity>();
            EntityPlayer self = capi.World.Player?.Entity;
            if (self == null)
            {
                return list;
            }
            Entity[] array = Nearby(capi, cfg, self, (Entity e) => e.Alive && GoblinFester.IsMarked(e));
            foreach (Entity entity in array)
            {
                if (entity.Pos.Dimension == self.Pos.Dimension)
                {
                    list.Add(entity);
                }
            }
            if (self.Alive && GoblinFester.IsMarked(self) && !list.Exists((Entity p) => p.EntityId == self.EntityId))
            {
                list.Add(self);
            }
            return list;
        }

        internal static List<Entity> GetAuraFlySources(ICoreClientAPI capi, RFMechanicsConfig cfg)
        {
            List<Entity> list = new List<Entity>();
            EntityPlayer self = capi.World.Player?.Entity;
            if (self == null)
            {
                return list;
            }
            Entity[] array = Nearby(capi, cfg, self, (Entity e) => e is EntityPlayer);
            foreach (Entity entity in array)
            {
                if (entity.Pos.Dimension == self.Pos.Dimension && GoblinRotAuraState.ReadVisual(entity).Active)
                {
                    list.Add(entity);
                }
            }
            if (GoblinRotAuraState.ReadVisual(self).Active && !list.Exists((Entity p) => p.EntityId == self.EntityId))
            {
                list.Add(self);
            }
            return list;
        }

        private static Entity[] Nearby(ICoreClientAPI capi, RFMechanicsConfig cfg, EntityPlayer self, ActionConsumable<Entity> match)
        {
            float num = (float)GoblinAuraMath.FiniteClamp(cfg.GoblinRotFliesRange, 32.0, 16.0, 48.0);
            BlockPos startPos = self.Pos.AsBlockPos.AddCopy(0f - num, 0f - num, 0f - num);
            BlockPos endPos = self.Pos.AsBlockPos.AddCopy(num, num, num);
            return capi.World.GetEntitiesInsideCuboid(startPos, endPos, match);
        }

        private static bool IsCoated(Entity e, RFMechanicsConfig cfg)
        {
            if (!CoatedHand(e, left: false, cfg))
            {
                return CoatedHand(e, left: true, cfg);
            }
            return true;
        }

        internal static bool CoatedHand(Entity e, bool left, RFMechanicsConfig cfg)
        {
            if (!e.Alive || !(e is EntityAgent entityAgent))
            {
                return false;
            }
            if (!left)
            {
                return GoblinWeaponCoat.HitsLeft(entityAgent.RightHandItemSlot?.Itemstack) > 0;
            }
            if (cfg.EnableGoblinCoatOffhandCue)
            {
                return GoblinWeaponCoat.HitsLeft(entityAgent.LeftHandItemSlot?.Itemstack) > 0;
            }
            return false;
        }

        private static bool HasVisual(EntityPlayer player, RFMechanicsConfig cfg, bool chargesOnly) => chargesOnly
            ? player.Alive && cfg.EnableGoblinSpitFlies && player.WatchedAttributes.GetInt("rfmechanics:spitCharges") > 0
                && RaceTraits.HasTrait(player.Player, cfg.GoblinTraitCode)
            : GoblinRotAuraState.ReadVisual(player).Active;
    }
}
