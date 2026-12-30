using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class GoblinGnawModSystem : ModSystem
{
    private const string Channel = "rfmechanics:goblin-gnaw-v1";

    private const string EatAnimation = "eat";

    private const int ChewIntervalMs = 500;

    private static readonly AssetLocation EatSound = new AssetLocation("game", "sounds/player/eat");

    private ICoreClientAPI? capi;

    private ICoreServerAPI? sapi;

    private IClientNetworkChannel? client;

    private IServerNetworkChannel? server;

    private long clientTick;

    private long chewTick;

    private long heldEntity;

    private double heldSeconds;

    private bool sent;

    private bool begun;

    private bool pressLatched;

    private readonly Dictionary<string, long> lastGnaw = new Dictionary<string, long>();

    private readonly Dictionary<string, (EntityPlayer Goblin, long StartedMs)> chewing = new Dictionary<string, (EntityPlayer, long)>();

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:goblin-gnaw-v1").RegisterMessageType<GoblinGnawRequest>().RegisterMessageType<GoblinGnawBegin>()
            .RegisterMessageType<GoblinGnawCancel>()
            .RegisterMessageType<GoblinGnawDone>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        client = api.Network.GetChannel("rfmechanics:goblin-gnaw-v1");
        client.SetMessageHandler<GoblinGnawDone>(OnDone);
        clientTick = api.Event.RegisterGameTickListener(ClientTick, 50);
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        server = api.Network.GetChannel("rfmechanics:goblin-gnaw-v1").SetMessageHandler<GoblinGnawRequest>(OnRequest).SetMessageHandler<GoblinGnawBegin>(OnBegin)
            .SetMessageHandler((IServerPlayer player, GoblinGnawCancel _) =>
            {
                StopChew(player.PlayerUID);
            });
        api.Event.PlayerDisconnect += Forget;
        chewTick = api.Event.RegisterGameTickListener(ChewTick, 500);
    }

    internal bool TryPress(ICoreClientAPI api)
    {
        if (!pressLatched)
        {
            return AimedTarget(api) != null;
        }
        return true;
    }

    private void ClientTick(float dt)
    {
        if (capi == null || client == null)
        {
            return;
        }
        if (!capi.Input.HotKeys.TryGetValue("rfraceability", out var value) || !capi.Input.KeyboardKeyStateRaw[value.CurrentMapping.KeyCode])
        {
            pressLatched = false;
            sent = false;
            DropHold();
        }
        else
        {
            if (sent)
            {
                return;
            }
            Entity entity = AimedTarget(capi);
            if (entity == null)
            {
                DropHold();
                return;
            }
            pressLatched = true;
            if (entity.EntityId != heldEntity)
            {
                DropHold();
                heldEntity = entity.EntityId;
            }
            if (!begun)
            {
                begun = true;
                client.SendPacket(new GoblinGnawBegin
                {
                    EntityId = heldEntity
                });
            }
            heldSeconds += dt;
            if (GoblinGnawRules.HoldReady(heldSeconds, RFMechanicsModSystem.Config.GoblinGnawHoldSeconds))
            {
                sent = true;
                begun = false;
                client.SendPacket(new GoblinGnawRequest
                {
                    EntityId = heldEntity
                });
            }
        }
    }

    private void DropHold()
    {
        if (begun)
        {
            client?.SendPacket(new GoblinGnawCancel());
        }
        begun = false;
        heldEntity = 0L;
        heldSeconds = 0.0;
    }

    private static Entity? AimedTarget(ICoreClientAPI api)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entityPlayer = api.World.Player?.Entity;
        if (config != null && config.EnableGoblinGnaw && entityPlayer != null && entityPlayer.Alive && RaceFeedbackModSystem.HasBehaviorState(entityPlayer) && api.Input.MouseGrabbed)
        {
            PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
            if (behavior != null && behavior.Race == PlayerRace.Goblin && (!config.EnableGoblinClamberStance || !GoblinClamberStance.IsActive(entityPlayer)))
            {
                Entity entity = api.World.Player?.CurrentEntitySelection?.Entity;
                if (!Gnawable(entity, entityPlayer, config))
                {
                    return null;
                }
                return entity;
            }
        }
        return null;
    }

    private void OnDone(GoblinGnawDone done)
    {
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (entityPlayer != null)
        {
            capi.World.PlaySoundAt(EatSound, entityPlayer, null, randomizePitch: true, 16f);
        }
    }

    private static bool Gnawable(Entity? target, EntityPlayer self, RFMechanicsConfig cfg)
    {
        if (target == null || target.Alive || !OrcRendModSystem.IsCarcass(target) || target.Pos.Dimension != self.Pos.Dimension)
        {
            return false;
        }
        EntityBehaviorHarvestable? behavior = target.GetBehavior<EntityBehaviorHarvestable>();
        if (behavior == null || behavior.IsHarvested)
        {
            return false;
        }
        Vec2f collisionBoxSize = target.Properties.CollisionBoxSize;
        if (GoblinGnawRules.IsSmallEnough(collisionBoxSize.X, collisionBoxSize.Y, cfg.GoblinGnawMaxVolume))
        {
            return OrcRendModSystem.InReach(self, target, cfg.GoblinGnawReach);
        }
        return false;
    }

    private static bool GoblinMayGnaw(IServerPlayer player, RFMechanicsConfig? cfg)
    {
        EntityPlayer entity = player.Entity;
        if (cfg != null && cfg.EnableGoblinGnaw && entity != null && entity.Alive && RaceTraits.HasTrait(player, cfg.GoblinTraitCode))
        {
            if (cfg.EnableGoblinClamberStance)
            {
                return !GoblinClamberStance.IsActive(entity);
            }
            return true;
        }
        return false;
    }

    private void OnBegin(IServerPlayer player, GoblinGnawBegin begin)
    {
        StopChew(player.PlayerUID);
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi != null && GoblinMayGnaw(player, config) && Gnawable(sapi.World.GetEntityById(begin.EntityId), player.Entity, config))
        {
            player.Entity.AnimManager?.StartAnimation("eat");
            chewing[player.PlayerUID] = (player.Entity, sapi.World.ElapsedMilliseconds);
            PlayChew(player.Entity, config);
        }
    }

    private void ChewTick(float dt)
    {
        if (chewing.Count == 0)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        List<string> list = null;
        foreach (KeyValuePair<string, (EntityPlayer, long)> item in chewing)
        {
            if (config == null || !item.Value.Item1.Alive || (double)(elapsedMilliseconds - item.Value.Item2) > (config.GoblinGnawHoldSeconds + 1.0) * 1000.0)
            {
                (list ?? (list = new List<string>())).Add(item.Key);
            }
            else
            {
                PlayChew(item.Value.Item1, config);
            }
        }
        if (list == null)
        {
            return;
        }
        foreach (string item2 in list)
        {
            StopChew(item2);
        }
    }

    private void PlayChew(EntityPlayer goblin, RFMechanicsConfig cfg)
    {
        sapi.World.PlaySoundAt(new AssetLocation(cfg.GoblinGnawSound), goblin, null, randomizePitch: true, 16f);
    }

    private void StopChew(string uid)
    {
        if (chewing.Remove(uid, out (EntityPlayer, long) value))
        {
            value.Item1.AnimManager?.StopAnimation("eat");
        }
    }

    private void OnRequest(IServerPlayer player, GoblinGnawRequest request)
    {
        StopChew(player.PlayerUID);
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || !GoblinMayGnaw(player, config))
        {
            return;
        }
        EntityPlayer entity = player.Entity;
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        if (lastGnaw.TryGetValue(player.PlayerUID, out var value) && (double)(elapsedMilliseconds - value) < config.GoblinGnawHoldSeconds * 1000.0)
        {
            return;
        }
        Entity entityById = sapi.World.GetEntityById(request.EntityId);
        if (Gnawable(entityById, entity, config))
        {
            EntityBehaviorDeadDecay behavior = entityById.GetBehavior<EntityBehaviorDeadDecay>();
            double hoursDead = ((behavior == null) ? 0.0 : (sapi.World.Calendar.TotalHours - behavior.TotalHoursDead));
            float num = (float)GoblinGnawRules.Satiety(config.GoblinGnawSatiety, hoursDead, config.GoblinGnawAgeBonusPerHour, config.GoblinGnawAgeBonusCap);
            if (num > 0f)
            {
                entity.ReceiveSaturation(num, EnumFoodCategory.Protein);
            }
            if (config.EnableGoblinGnawBones)
            {
                DropBone(entityById, entity, config);
            }
            entityById.WatchedAttributes.SetBool("harvested", value: true);
            sapi.World.DespawnEntity(entityById, new EntityDespawnData
            {
                Reason = EnumDespawnReason.PickedUp
            });
            lastGnaw[player.PlayerUID] = elapsedMilliseconds;
            server?.SendPacket(new GoblinGnawDone(), player);
        }
    }

    private void DropBone(Entity carcass, EntityPlayer goblin, RFMechanicsConfig cfg)
    {
        string text = null;
        JsonObject[] array = carcass.Properties.Server?.BehaviorsAsJsonObj;
        if (array != null)
        {
            JsonObject[] array2 = array;
            foreach (JsonObject jsonObject in array2)
            {
                if (jsonObject["code"].AsString() == "deaddecay")
                {
                    text = jsonObject["decayedBlock"].AsString();
                    break;
                }
            }
        }
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        BlockDropItemStack[] array3 = sapi.World.GetBlock(new AssetLocation(text))?.Drops;
        if (array3 == null)
        {
            return;
        }
        string[] array4 = new string[array3.Length];
        for (int j = 0; j < array3.Length; j++)
        {
            array4[j] = array3[j]?.Code?.Path ?? "";
        }
        string text2 = GoblinGnawRules.FirstBoneDrop(array4);
        if (text2 != null)
        {
            BlockDropItemStack blockDropItemStack = array3[Array.IndexOf(array4, text2)];
            Item item = ((blockDropItemStack.Type == EnumItemClass.Item) ? sapi.World.GetItem(blockDropItemStack.Code) : null);
            if (item != null && sapi.World.SpawnItemEntity(new ItemStack(item), carcass.Pos.XYZ) is EntityItem entityItem)
            {
                entityItem.ByPlayerUid = goblin.PlayerUID;
                entityItem.itemSpawnedMilliseconds = GoblinGnawRules.BoneSpawnedMs(sapi.World.ElapsedMilliseconds, cfg.GoblinGnawBoneNoPickupSeconds);
            }
        }
    }

    private void Forget(IServerPlayer player)
    {
        StopChew(player.PlayerUID);
        lastGnaw.Remove(player.PlayerUID);
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(clientTick);
        }
        if (sapi != null)
        {
            sapi.Event.PlayerDisconnect -= Forget;
            sapi.Event.UnregisterGameTickListener(chewTick);
        }
        base.Dispose();
    }
}
