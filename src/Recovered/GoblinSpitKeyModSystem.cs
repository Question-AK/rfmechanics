using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public class GoblinSpitKeyModSystem : ModSystem
{
    private const string Channel = "rfmechanics-goblinspit";

    private ICoreServerAPI? sapi;

    private IClientNetworkChannel? clientChannel;

    private RFMechanicsConfig serverConfig = new RFMechanicsConfig();

    private readonly GoblinBladeClean bladeClean = new GoblinBladeClean();

    private long lastSentMs;

    public override void Start(ICoreAPI api)
    {
        base.Start(api);
        api.Network.RegisterChannel("rfmechanics-goblinspit").RegisterMessageType<GoblinSpitKeyRequest>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        base.StartClientSide(api);
        clientChannel = api.Network.GetChannel("rfmechanics-goblinspit");
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);
        sapi = api;
        try
        {
            serverConfig = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Goblin spit key using defaults: {0}", ex.Message);
        }
        api.Network.GetChannel("rfmechanics-goblinspit").SetMessageHandler<GoblinSpitKeyRequest>(OnRequest);
    }

    internal bool TryPress(ICoreClientAPI api)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableGoblinSpitKeyPacket)
        {
            IClientNetworkChannel? clientNetworkChannel = clientChannel;
            if (clientNetworkChannel != null && clientNetworkChannel.Connected)
            {
                if (!ModifiersMatchBinding(api))
                {
                    return false;
                }
                long elapsedMilliseconds = api.World.ElapsedMilliseconds;
                if (elapsedMilliseconds - lastSentMs < 200)
                {
                    return true;
                }
                lastSentMs = elapsedMilliseconds;
                clientChannel.SendPacket(new GoblinSpitKeyRequest());
                return true;
            }
        }
        return false;
    }

    private static bool ModifiersMatchBinding(ICoreClientAPI api)
    {
        if (!api.Input.HotKeys.TryGetValue("rfraceability", out var value))
        {
            return false;
        }
        KeyCombination currentMapping = value.CurrentMapping;
        bool[] keyboardKeyStateRaw = api.Input.KeyboardKeyStateRaw;
        return GoblinSpitKeyRules.ModifiersMatch(currentMapping.Ctrl, currentMapping.Shift, currentMapping.Alt, keyboardKeyStateRaw[3] || keyboardKeyStateRaw[4], keyboardKeyStateRaw[1] || keyboardKeyStateRaw[2], keyboardKeyStateRaw[5] || keyboardKeyStateRaw[6]);
    }

    private void OnRequest(IServerPlayer player, GoblinSpitKeyRequest request)
    {
        RFMechanicsConfig rFMechanicsConfig = serverConfig;
        if (sapi == null || !rFMechanicsConfig.EnableGoblinSpitKeyPacket || !rFMechanicsConfig.EnableGoblinSpitCharges || !RaceTraits.HasTrait(player, rFMechanicsConfig.GoblinTraitCode))
        {
            return;
        }
        EntityPlayer entity = player.Entity;
        if (entity == null)
        {
            return;
        }
        IWorldAccessor world = sapi.World;
        BlockSelection currentBlockSelection = player.CurrentBlockSelection;
        BEBehaviorShapeFromAttributes bEBehaviorShapeFromAttributes = ((currentBlockSelection == null) ? null : world.BlockAccessor.GetBlock(currentBlockSelection.Position)?.GetBEBehavior<BEBehaviorShapeFromAttributes>(currentBlockSelection.Position));
        ItemSlot activeHotbarSlot = player.InventoryManager.ActiveHotbarSlot;
        bool flag = rFMechanicsConfig.EnableGoblinClamberStance && GoblinClamberStance.IsActive(entity);
        switch (GoblinSpitKeyRules.Decide(flag, bEBehaviorShapeFromAttributes != null, activeHotbarSlot != null && GoblinWeaponCoat.IsMeleeWeapon(world, activeHotbarSlot), rFMechanicsConfig.EnableGoblinWeaponCoat))
        {
        case GoblinSpitAction.Repair:
            Repair(player, entity, currentBlockSelection, bEBehaviorShapeFromAttributes, rFMechanicsConfig);
            break;
        case GoblinSpitAction.Coat:
            if (GoblinBladeCleanRules.ShouldClean(rFMechanicsConfig.EnableGoblinBladeClean, GoblinWeaponCoat.HitsLeft(activeHotbarSlot.Itemstack), GoblinBladeClean.EarthInAim(world, currentBlockSelection)))
            {
                bladeClean.Clean(player, activeHotbarSlot, currentBlockSelection, rFMechanicsConfig);
            }
            else
            {
                Coat(world, entity, activeHotbarSlot, rFMechanicsConfig);
            }
            break;
        default:
            if (!flag)
            {
                RaceFeedbackModSystem.Send(entity, "spit-invalid");
            }
            break;
        }
    }

    private void Repair(IServerPlayer player, EntityPlayer entity, BlockSelection blockSel, BEBehaviorShapeFromAttributes clutter, RFMechanicsConfig cfg)
    {
        if (!sapi.World.Claims.TryAccess(player, blockSel.Position, EnumBlockAccessFlags.BuildOrBreak))
        {
            player.SendIngameError("noprivilege", "You don't have access to build here.");
            return;
        }
        int num = entity.WatchedAttributes.GetInt("rfmechanics:spitCharges");
        if (num <= 0)
        {
            RaceFeedbackModSystem.Send(entity, "spit-empty");
            return;
        }
        if (clutter.repairState >= 1f || clutter.reparability <= 1)
        {
            RaceFeedbackModSystem.Send(entity, "spit-full");
            return;
        }
        double spitRepairGain = cfg.SpitRepairGain;
        if (spitRepairGain < 0.001)
        {
            RaceFeedbackModSystem.Send(entity, "spit-invalid");
            return;
        }
        clutter.repairState += (float)(spitRepairGain * 5.0 / (double)(clutter.reparability - 1));
        clutter.Blockentity.MarkDirty();
        int num2 = num - 1;
        entity.WatchedAttributes.SetInt("rfmechanics:spitCharges", num2);
        sapi.World.PlaySoundAt(AssetLocation.Create("sounds/player/gluerepair"), blockSel.Position, 0.0, player, randomizePitch: true, 8f);
        RaceFeedbackModSystem.Send(entity, (num2 == 0) ? "spit-last" : "spit-repaired");
    }

    private void Coat(IWorldAccessor world, EntityPlayer entity, ItemSlot hand, RFMechanicsConfig cfg)
    {
        ItemStack itemstack = hand.Itemstack;
        int num = GoblinWeaponCoat.HitsLeft(itemstack);
        if (num > 0 && !cfg.GoblinCoatTopUp)
        {
            RaceFeedbackModSystem.Send(entity, "spit-still-coated");
            return;
        }
        if (!GoblinCoatRules.NeedsCoat(num, cfg.GoblinCoatHits))
        {
            RaceFeedbackModSystem.Send(entity, "spit-full");
            return;
        }
        int num2 = entity.WatchedAttributes.GetInt("rfmechanics:spitCharges");
        if (num2 <= 0)
        {
            RaceFeedbackModSystem.Send(entity, "spit-empty");
            return;
        }
        GoblinWeaponCoat.Store(itemstack, GoblinCoatRules.Apply(cfg.GoblinCoatHits));
        hand.MarkDirty();
        int num3 = num2 - 1;
        entity.WatchedAttributes.SetInt("rfmechanics:spitCharges", num3);
        world.PlaySoundAt(AssetLocation.Create("sounds/player/gluerepair"), entity, null, randomizePitch: true, 8f);
        RaceFeedbackModSystem.Send(entity, (num3 == 0) ? "spit-last" : "spit-coated");
    }
}
