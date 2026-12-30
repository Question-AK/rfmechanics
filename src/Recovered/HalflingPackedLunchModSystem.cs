using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class HalflingPackedLunchModSystem : ModSystem
{
    internal const string WrapKey = "rfmechanics:packedlunchwrap";

    private const string CommandName = "rfhalflinglunch";

    private static readonly AssetLocation WrapSound = new AssetLocation("game", "sounds/block/cloth");

    private static readonly string[] WrapInventories = new string[2] { "hotbar", "backpack" };

    private ICoreClientAPI? capi;

    private ICoreServerAPI? sapi;

    private long clientTick;

    private double heldSeconds;

    private bool sent;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        clientTick = api.Event.RegisterGameTickListener(ClientTick, 50);
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.ChatCommands.Create("rfhalflinglunch").WithDescription("Wrap the meal in a Halfling's active hand, or a bowl on the ground in front of an empty hand, as a packed lunch, using one wrap from the hotbar or backpack.").RequiresPrivilege(Privilege.chat)
            .HandleWith((TextCommandCallingArgs args) => Pack(args.Caller.Player));
    }

    private void ClientTick(float dt)
    {
        if (capi == null)
        {
            return;
        }
        if (!capi.Input.HotKeys.TryGetValue("rfraceability", out var value) || !IsChordHeld(value.CurrentMapping))
        {
            heldSeconds = 0.0;
            sent = false;
        }
        else
        {
            if (sent)
            {
                return;
            }
            IPlayer player = capi.World.Player;
            if (player == null || Evaluate(player, capi.World, out ItemSlot _, out BlockEntityMeal _) != PackedLunchRefusal.None)
            {
                heldSeconds = 0.0;
                return;
            }
            heldSeconds += dt;
            if (!(heldSeconds * 1000.0 < (double)RFMechanicsModSystem.Config.HalflingPackedLunchHoldMs))
            {
                sent = true;
                capi.SendChatMessage("/rfhalflinglunch");
            }
        }
    }

    private bool IsChordHeld(KeyCombination mapping)
    {
        bool[] keyboardKeyStateRaw = capi.Input.KeyboardKeyStateRaw;
        bool flag = keyboardKeyStateRaw[1] || keyboardKeyStateRaw[2];
        bool flag2 = keyboardKeyStateRaw[3] || keyboardKeyStateRaw[4];
        bool flag3 = keyboardKeyStateRaw[5] || keyboardKeyStateRaw[6];
        if (keyboardKeyStateRaw[mapping.KeyCode] && flag == mapping.Shift && flag2 == mapping.Ctrl)
        {
            return flag3 == mapping.Alt;
        }
        return false;
    }

    private static PackedLunchRefusal Evaluate(IPlayer player, IWorldAccessor world, out ItemSlot? wrapSlot, out BlockEntityMeal? placed)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entity = player.Entity;
        ItemStack itemStack = player.InventoryManager.ActiveHotbarSlot?.Itemstack;
        BlockMeal blockMeal = ((itemStack?.Collectible is BlockMeal blockMeal2 && !(blockMeal2 is BlockPie)) ? blockMeal2 : null);
        placed = ((blockMeal == null) ? FindPlacedBowl(player, world) : null);
        wrapSlot = ((config == null) ? null : FindWrap(player, config.HalflingPackedLunchWraps));
        bool enabled = config?.EnableHalflingPackedLunch ?? false;
        int isHalfling;
        if (entity != null && entity.Alive)
        {
            PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
            isHalfling = ((behavior != null && behavior.Race == PlayerRace.Halfling) ? 1 : 0);
        }
        else
        {
            isHalfling = 0;
        }
        PackedLunchRefusal packedLunchRefusal = HalflingPackedLunchRules.Check(enabled, (byte)isHalfling != 0, blockMeal != null || (placed != null && itemStack == null), blockMeal?.GetQuantityServings(world, itemStack) ?? placed?.QuantityServings ?? 0f, itemStack?.Attributes.GetBool("rfmechanics:packedlunch") ?? false, wrapSlot != null);
        if (packedLunchRefusal != PackedLunchRefusal.NotMeal || placed == null)
        {
            return packedLunchRefusal;
        }
        return PackedLunchRefusal.HandNotEmpty;
    }

    private static BlockEntityMeal? FindPlacedBowl(IPlayer player, IWorldAccessor world)
    {
        BlockPos blockPos = player.CurrentBlockSelection?.Position;
        if (blockPos == null)
        {
            return null;
        }
        BlockEntityMeal blockEntity = world.BlockAccessor.GetBlockEntity<BlockEntityMeal>(blockPos);
        if (!(blockEntity?.Block is BlockMeal blockMeal) || blockMeal is BlockPie)
        {
            return null;
        }
        return blockEntity;
    }

    private static ItemSlot? FindWrap(IPlayer player, string[] wraps)
    {
        string[] wrapInventories = WrapInventories;
        foreach (string inventoryClassName in wrapInventories)
        {
            IInventory ownInventory = player.InventoryManager.GetOwnInventory(inventoryClassName);
            if (ownInventory == null)
            {
                continue;
            }
            foreach (ItemSlot item in ownInventory)
            {
                AssetLocation assetLocation = item.Itemstack?.Collectible?.Code;
                if (assetLocation != null && HalflingPackedLunchRules.IsWrapCode(assetLocation.ToString(), wraps))
                {
                    return item;
                }
            }
        }
        return null;
    }

    private TextCommandResult Pack(IPlayer? player)
    {
        if (sapi == null || player?.Entity == null)
        {
            return TextCommandResult.Success();
        }
        PackedLunchRefusal packedLunchRefusal = Evaluate(player, sapi.World, out ItemSlot wrapSlot, out BlockEntityMeal placed);
        if (packedLunchRefusal != PackedLunchRefusal.None)
        {
            return TextCommandResult.Success(RefusalText(packedLunchRefusal));
        }
        ItemSlot activeHotbarSlot = player.InventoryManager.ActiveHotbarSlot;
        if (placed != null)
        {
            BlockPos pos = placed.Pos;
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableHalflingPackedLunchClaimCheck && !sapi.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use))
            {
                return TextCommandResult.Success();
            }
            ItemStack itemstack = placed.Block.OnPickBlock(sapi.World, pos);
            sapi.World.BlockAccessor.SetBlock(0, pos);
            activeHotbarSlot.Itemstack = itemstack;
        }
        activeHotbarSlot.Itemstack.Attributes.SetBool("rfmechanics:packedlunch", value: true);
        activeHotbarSlot.Itemstack.Attributes.SetString("rfmechanics:packedlunchwrap", wrapSlot.Itemstack.Collectible.Code.ToString());
        activeHotbarSlot.MarkDirty();
        wrapSlot.TakeOut(1);
        wrapSlot.MarkDirty();
        sapi.World.PlaySoundAt(WrapSound, player.Entity, null, randomizePitch: true, 8f, 0.8f);
        return TextCommandResult.Success();
    }

    private static string RefusalText(PackedLunchRefusal refusal)
    {
        return refusal switch
        {
            PackedLunchRefusal.Disabled => "Packed lunches are disabled.", 
            PackedLunchRefusal.NotHalfling => "Only Halflings pack lunches.", 
            PackedLunchRefusal.NotMeal => "Hold a meal bowl, or look at one on the ground, to pack a lunch.", 
            PackedLunchRefusal.HandNotEmpty => "Empty your hand to pack a lunch from a bowl on the ground.", 
            PackedLunchRefusal.Empty => "That bowl is empty.", 
            PackedLunchRefusal.AlreadyPacked => "That lunch is already packed.", 
            PackedLunchRefusal.NoWrap => "You need a wrap, such as cattail or papyrus tops.", 
            _ => "", 
        };
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(clientTick);
            HalflingPackedLunchRenderPatch.DisposeMeshes();
        }
        base.Dispose();
    }
}
