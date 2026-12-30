using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;

namespace rfmechanics;

internal static class GoblinMushroom
{
    internal const string AttributeKey = "rfmechanics:goblinMushroom";

    internal const string PhaseKey = "phase";

    private const string EndKey = "end";

    private const string BurstSpeedName = "goblin-mushroom";

    private const string HangoverSource = "rfmechanics-goblin-hangover";

    internal static int GetPhase(Entity entity)
    {
        return entity.WatchedAttributes.GetTreeAttribute("rfmechanics:goblinMushroom")?.GetInt("phase") ?? 0;
    }

    internal static bool IsGoblin(EntityPlayer player, RFMechanicsConfig cfg)
    {
        IPlayer player2 = player.World.PlayerByUid(player.PlayerUID);
        if (player2 != null)
        {
            return RaceTraits.HasTrait(player2, cfg.GoblinTraitCode);
        }
        return false;
    }

    internal static void Enter(EntityPlayer player, int phase, RFMechanicsConfig cfg)
    {
        double num = GoblinMushroomRules.PhaseSeconds(phase, cfg.GoblinMushroomBurstSeconds, cfg.GoblinMushroomHangoverSeconds);
        double end = Now(player) + num;
        TreeAttribute treeAttribute = new TreeAttribute();
        treeAttribute.SetInt("phase", phase);
        treeAttribute.SetDouble("end", end);
        player.WatchedAttributes.SetAttribute("rfmechanics:goblinMushroom", treeAttribute);
        if (phase == 1)
        {
            GoblinTimedSpeed.Set(player, "goblin-mushroom", cfg.GoblinMushroomBurstSpeed, num);
        }
        else
        {
            GoblinTimedSpeed.Set(player, "goblin-mushroom", 0.0, 0.0);
            player.Stats.Set("walkspeed", "rfmechanics-goblin-hangover", (float)cfg.GoblinMushroomHangoverSpeed);
        }
        player.World.RegisterCallback((float _) =>
        {
            Advance(player, phase, end);
        }, (int)(num * 1000.0));
    }

    internal static void Clear(Entity entity)
    {
        if (entity.WatchedAttributes.HasAttribute("rfmechanics:goblinMushroom"))
        {
            entity.WatchedAttributes.RemoveAttribute("rfmechanics:goblinMushroom");
            entity.Stats.Remove("walkspeed", "rfmechanics-goblin-hangover");
            GoblinTimedSpeed.Set(entity, "goblin-mushroom", 0.0, 0.0);
        }
    }

    private static void Advance(EntityPlayer player, int phase, double end)
    {
        try
        {
            ITreeAttribute treeAttribute = player.WatchedAttributes.GetTreeAttribute("rfmechanics:goblinMushroom");
            if (treeAttribute != null && treeAttribute.GetInt("phase") == phase && treeAttribute.GetDouble("end") == end)
            {
                int num = GoblinMushroomRules.NextPhase(phase);
                RFMechanicsConfig config = RFMechanicsModSystem.Config;
                if (num == 0 || config == null)
                {
                    Clear(player);
                }
                else
                {
                    Enter(player, num, config);
                }
            }
        }
        catch (Exception)
        {
        }
    }

    private static double Now(Entity entity)
    {
        return (double)entity.World.ElapsedMilliseconds / 1000.0;
    }
}
