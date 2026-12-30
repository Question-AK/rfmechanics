using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

namespace rfmechanics;

public class HalflingStateBehavior(Entity entity) : EntityBehavior(entity)
{
    public const string StateAttributeKey = "rfmechanics:halflingstate";

    public const string BarefootAttributeKey = "rfmechanics:halflingbarefoot";

    private const string StatSource = "rf-halfling-state";

    private const string ToleranceStat = "slowtox:tolerance";

    private const string CharacterInventory = "character";

    private float accum;

    private bool active;

    private HalflingState state = HalflingState.Fed;

    private bool barefoot;

    private string StateName
    {
        get
        {
            if (state != HalflingState.Hungry)
            {
                if (state != HalflingState.WellFed)
                {
                    return "fed";
                }
                return "wellfed";
            }
            return "hungry";
        }
    }

    public override string PropertyName()
    {
        return "rfhalflingstate";
    }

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
        if (accum < (float)config.HalflingStateTickSeconds)
        {
            return;
        }
        accum = 0f;
        if (!config.EnableHalflingState || !IsHalfling(config))
        {
            if (active)
            {
                Deactivate();
            }
            return;
        }
        EntityBehaviorHunger behavior = entity.GetBehavior<EntityBehaviorHunger>();
        if (behavior == null || behavior.MaxSaturation <= 0f)
        {
            return;
        }
        float maxSaturation = behavior.MaxSaturation;
        double[] levelFractions = new double[5]
        {
            behavior.FruitLevel / maxSaturation,
            behavior.VegetableLevel / maxSaturation,
            behavior.ProteinLevel / maxSaturation,
            behavior.GrainLevel / maxSaturation,
            behavior.DairyLevel / maxSaturation
        };
        HalflingState halflingState = HalflingStateRules.Evaluate(state, behavior.Saturation / maxSaturation, levelFractions, config.HalflingHungryEnterFraction, config.HalflingHungryClearFraction, config.HalflingWellFedLevelFraction, config.HalflingWellFedClearLevelFraction, config.HalflingWellFedMinCategories);
        bool flag = IsBarefoot();
        if (!active || halflingState != state || flag != barefoot)
        {
            bool flag2 = active;
            HalflingState previous = state;
            bool previousBarefoot = barefoot;
            state = halflingState;
            barefoot = flag;
            active = true;
            ApplyStats(config);
            Publish();
            if (flag2)
            {
                Announce(previous, previousBarefoot);
            }
        }
    }

    public override void OnEntityDespawn(EntityDespawnData despawn)
    {
        if (active)
        {
            Deactivate();
        }
    }

    private bool IsHalfling(RFMechanicsConfig cfg)
    {
        if (!(entity is EntityPlayer entityPlayer))
        {
            return false;
        }
        return RaceTraits.HasTrait(entityPlayer.World.PlayerByUid(entityPlayer.PlayerUID), cfg.HalflingTraitCode);
    }

    private bool IsBarefoot()
    {
        IInventory inventory = (entity as EntityPlayer)?.Player?.InventoryManager?.GetOwnInventory("character");
        int num = 4;
        if (inventory != null && inventory.Count > num)
        {
            return inventory[num]?.Empty ?? false;
        }
        return false;
    }

    private void ApplyStats(RFMechanicsConfig cfg)
    {
        bool flag = state == HalflingState.WellFed;
        float value;
        if (state != HalflingState.Hungry)
        {
            value = (flag ? ((float)cfg.HalflingWellFedMaxHpExtraPoints) : 0f);
        }
        else
        {
            value = (float)cfg.HalflingHungryMaxHpExtraPoints;
        }
        float value2;
        if (state != HalflingState.Hungry)
        {
            value2 = (flag ? ((float)cfg.HalflingWellFedToxToleranceMul) : ((float)cfg.HalflingFedToxToleranceMul));
        }
        else
        {
            value2 = (float)cfg.HalflingHungryToxToleranceMul;
        }
        entity.Stats.Set("maxhealthExtraPoints", "rf-halfling-state", value);
        entity.Stats.Set("warmthBonus", "rf-halfling-state", flag ? ((float)cfg.HalflingWellFedWarmthBonus) : 0f);
        entity.Stats.Set("slowtox:tolerance", "rf-halfling-state", value2);
        entity.Stats.Set("animalSeekingRange", "rf-halfling-state", (flag && barefoot) ? ((float)cfg.HalflingBarefootWellFedAnimalSeekingRangeDelta) : 0f);
        entity.Stats.Set("walkspeed", "rf-halfling-state", barefoot ? ((float)cfg.HalflingBarefootWalkSpeedDelta) : 0f);
        entity.GetBehavior<EntityBehaviorHealth>()?.UpdateMaxHealth();
    }

    private void Announce(HalflingState previous, bool previousBarefoot)
    {
        string text = null;
        if (state == HalflingState.WellFed && barefoot && !((previous == HalflingState.WellFed) & previousBarefoot))
        {
            text = "quiet-feet";
        }
        else if (state == HalflingState.Hungry && !barefoot && (previous != HalflingState.Hungry || previousBarefoot))
        {
            text = "loud-feet";
        }
        else if (state != previous)
        {
            text = StateName;
        }
        if (text != null)
        {
            RaceFeedbackModSystem.Send(entity, "halfling-" + text);
        }
    }

    private void Publish()
    {
        string stateName = StateName;
        SyncedTreeAttribute watchedAttributes = entity.WatchedAttributes;
        if (watchedAttributes.GetString("rfmechanics:halflingstate") != stateName)
        {
            watchedAttributes.SetString("rfmechanics:halflingstate", stateName);
            watchedAttributes.MarkPathDirty("rfmechanics:halflingstate");
        }
        if (!watchedAttributes.HasAttribute("rfmechanics:halflingbarefoot") || watchedAttributes.GetBool("rfmechanics:halflingbarefoot") != barefoot)
        {
            watchedAttributes.SetBool("rfmechanics:halflingbarefoot", barefoot);
            watchedAttributes.MarkPathDirty("rfmechanics:halflingbarefoot");
        }
    }

    private void Deactivate()
    {
        entity.Stats.Remove("maxhealthExtraPoints", "rf-halfling-state");
        entity.Stats.Remove("warmthBonus", "rf-halfling-state");
        entity.Stats.Remove("slowtox:tolerance", "rf-halfling-state");
        entity.Stats.Remove("animalSeekingRange", "rf-halfling-state");
        entity.Stats.Remove("walkspeed", "rf-halfling-state");
        entity.GetBehavior<EntityBehaviorHealth>()?.UpdateMaxHealth();
        entity.WatchedAttributes.RemoveAttribute("rfmechanics:halflingstate");
        entity.WatchedAttributes.RemoveAttribute("rfmechanics:halflingbarefoot");
        active = false;
        state = HalflingState.Fed;
        barefoot = false;
    }
}
