using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics
{
    public sealed class RFGoblinScoutingBehavior : EntityBehavior
    {
        private const string Source = "goblinscouting";

        private float accum;
        private float lastWalkspeed = 1f;

        public RFGoblinScoutingBehavior(Entity entity) : base(entity) { }

        public override string PropertyName() => "rfgoblinscouting";

        public override void OnGameTick(float deltaTime)
        {
            if (entity.World.Side != EnumAppSide.Server)
            {
                return;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null)
            {
                return;
            }
            accum += deltaTime;
            if ((double)accum < config.GoblinScoutingMovementTickInterval)
            {
                return;
            }
            accum = 0f;
            float num = 1f;
            if (config.EnableGoblinScouting && entity is EntityPlayer entityPlayer && GoblinScoutingPatch.IsGoblin(entityPlayer, config))
            {
                bool flag = GoblinDarkCrawl.IsCrawling(entityPlayer);
                bool sneak = entityPlayer.Controls.Sneak;
                if (flag | sneak)
                {
                    bool dark = GoblinScoutingPatch.IsDark(entityPlayer, config);
                    bool heldLight = GoblinScoutingPatch.HasEmittingHeldLight(entityPlayer);
                    if (GoblinDarkSpeedRules.CrawlBonusActive(config.EnableGoblinDarkCrawl, flag, dark, heldLight))
                    {
                        num += (float)GoblinDarkCrawl.ExtraDelta(entityPlayer, config, "goblinscouting");
                    }
                    else if (GoblinDarkSpeedRules.SneakBonusActive(config.EnableGoblinScouting, sneak, dark, heldLight))
                    {
                        num += (float)(config.GoblinScoutingSneakSpeedBonus + config.GoblinScoutingDarknessWalkSpeedBonus);
                    }
                }
            }
            TrySet(num, config);
        }

        private void TrySet(float walkspeed, RFMechanicsConfig cfg)
        {
            if (Math.Abs(walkspeed - lastWalkspeed) <= cfg.GoblinScoutingStatWriteThreshold) return;
            entity.Stats.Set("walkspeed", "goblinscouting", walkspeed - 1f);
            lastWalkspeed = walkspeed;
        }
    }
}
