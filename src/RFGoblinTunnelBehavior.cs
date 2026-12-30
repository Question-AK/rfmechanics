using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using System;

namespace rfmechanics
{
    /// <summary>
    /// Server-authoritative walkspeed bonus for Goblins tunneling under diggable earth.
    /// Condition is a narrow directional check, not RFTreeProximityBehavior's radius WalkBlocks
    /// scan: two block reads straight up from the player's head (+1, +2), checking for diggable
    /// earth via GoblinSpitPackingPatch.IsGoblinEarth -- delegated there rather than maintaining
    /// a separate prefix list, so this can never drift out of sync with
    /// GoblinSpitPackingPatch.ResolveConversionTarget's own family set.
    /// Hysteresis: entering the bonus only needs the near sample to qualify; clearing it
    /// requires BOTH samples to fail, so standing at a tunnel mouth doesn't flicker the bonus.
    /// Writes Stats.Set("walkspeed", "tunneling", value) -- a source distinct from
    /// "trait"/"treeproximity", so it stacks additively via the WeightedSum blend.
    /// </summary>
    public class RFGoblinTunnelBehavior : EntityBehavior
    {
        private const string BonusName = "tunnel";

        private float accum;
        private bool underEarth;

        public RFGoblinTunnelBehavior(Entity entity) : base(entity) { }

        public override string PropertyName() => "rfgoblintunnel";

        public override void OnGameTick(float deltaTime)
        {
            if (entity.World.Side != EnumAppSide.Server)
            {
                return;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null || !config.EnableGoblinTunnelSpeed)
            {
                return;
            }
            accum += deltaTime;
            if (!(accum < (float)config.GoblinTunnelTickInterval))
            {
                accum = 0f;
                if (!IsGoblin())
                {
                    underEarth = false;
                    GoblinTimedSpeed.Set(entity, "tunnel", 0.0, 0.0);
                }
                else
                {
                    UpdateHysteresis();
                    GoblinTimedSpeed.Set(entity, "tunnel", underEarth ? config.GoblinTunnelSpeedBonus : 0.0, config.GoblinTunnelTickInterval * 2.0 + 1.0);
                }
            }
        }

        // charClass null-check is load-bearing: HasTrait returns true for a null class by default.
        private bool IsGoblin()
        {
            var cfg = RFMechanicsModSystem.Config;
            if (cfg == null) return false;
            if (entity is not EntityPlayer player) return false;

            IPlayer iplayer = player.World.PlayerByUid(player.PlayerUID);
            return RaceTraits.HasTrait(iplayer, cfg.GoblinTraitCode);
        }

        private void UpdateHysteresis()
        {
            IBlockAccessor blockAccessor = entity.World.BlockAccessor;
            int num = (int)Math.Ceiling(entity.Pos.Y + (double)entity.CollisionBox.Y2);
            BlockPos blockPos = new BlockPos((int)entity.Pos.X, num + 1, (int)entity.Pos.Z, entity.Pos.Dimension);
            bool flag = GoblinEarth.IsGoblinEarth(entity.World, blockAccessor.GetBlock(blockPos));
            blockPos.Y = num + 2;
            bool flag2 = GoblinEarth.IsGoblinEarth(entity.World, blockAccessor.GetBlock(blockPos));
            if (flag)
            {
                underEarth = true;
            }
            else if (!flag2)
            {
                underEarth = false;
            }
        }
    }
}
