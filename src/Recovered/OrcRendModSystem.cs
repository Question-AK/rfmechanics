using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class OrcRendModSystem : ModSystem
{
    private const string Channel = "rfmechanics:orc-rend-v1";

    private const string FallbackDeathKey = "rf-rend-deathhours";

    internal const string RendAtKey = "rf-orc-rend-at";

    internal const string FrenzyUntilKey = "rf-orc-frenzy-until";

    private static readonly AssetLocation EatSound = new AssetLocation("game", "sounds/player/eat");

    private static readonly AssetLocation SplatterSound = new AssetLocation("downed", "sounds/splatter2");

    private ICoreClientAPI? capi;

    private ICoreServerAPI? sapi;

    private IClientNetworkChannel? client;

    private IServerNetworkChannel? server;

    private long clientTick;

    private long bloodedTick;

    private long heldEntity;

    private double heldSeconds;

    private bool sent;

    private bool downedInstalled;

    private readonly Dictionary<string, long> lastRend = new Dictionary<string, long>();

    private readonly Dictionary<string, (long EntityId, long StartedMs)> holds = new Dictionary<string, (long, long)>();

    private OrcRendBloodDecals? bloodDecals;

    private readonly OrcRendChew chew = new OrcRendChew();

    public event Action<EntityPlayer, Entity, double>? Rent;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:orc-rend-v1").RegisterMessageType<OrcRendRequest>().RegisterMessageType<OrcRendDone>();
        OrcRendChew.Register(api);
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        client = api.Network.GetChannel("rfmechanics:orc-rend-v1");
        client.SetMessageHandler<OrcRendDone>(OnDone);
        clientTick = api.Event.RegisterGameTickListener(ClientTick, 50);
        chew.Init(api);
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        server = api.Network.GetChannel("rfmechanics:orc-rend-v1");
        server.SetMessageHandler<OrcRendRequest>(OnRequest);
        api.Event.PlayerDisconnect += Forget;
        downedInstalled = api.ModLoader.IsModEnabled("downed");
        Rent += StartBlooded;
        bloodedTick = api.Event.RegisterGameTickListener(ExpireBlooded, 1000);
        bloodDecals = new OrcRendBloodDecals();
        bloodDecals.Init(api);
        chew.Init(api);
    }

    private static void StartBlooded(EntityPlayer orc, Entity carcass, double scale)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        double num = Math.Clamp(scale, config?.RendBloodedScaleMin ?? 0.5, config?.RendBloodedScaleMax ?? 1.5);
        OrcState.StartBlooded(orc, (config?.RendBloodedMinutes ?? 10.0) * num);
    }

    private void ExpireBlooded(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        double ceilingMinutes = (config?.RendBloodedMinutes ?? 10.0) * (config?.RendBloodedScaleMax ?? 1.5);
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            if (player.Entity != null)
            {
                OrcState.ExpireBlooded(player.Entity, ceilingMinutes);
            }
        }
    }

    private void ClientTick(float dt)
    {
        if (capi == null || client == null)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        bool flag = config?.EnableOrcRendBySize ?? false;
        if (!capi.Input.HotKeys.TryGetValue("rfraceability", out var value) || !(flag ? IsChordHeld(value.CurrentMapping) : capi.Input.KeyboardKeyStateRaw[value.CurrentMapping.KeyCode]))
        {
            heldEntity = 0L;
            heldSeconds = 0.0;
            sent = false;
            chew.End();
        }
        else
        {
            if (sent)
            {
                return;
            }
            EntityPlayer entityPlayer = capi.World.Player?.Entity;
            Entity entity = capi.World.Player?.CurrentEntitySelection?.Entity;
            if (config != null && config.EnableRend && entityPlayer != null && entityPlayer.Alive && RaceFeedbackModSystem.HasBehaviorState(entityPlayer) && capi.Input.MouseGrabbed)
            {
                PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
                if (behavior != null && behavior.Race == PlayerRace.Orc && IsCarcass(entity) && InReach(entityPlayer, entity, config.RendReach))
                {
                    bool flag2 = entity.EntityId != heldEntity;
                    heldSeconds = OrcRendRules.HoldSeconds(heldEntity, heldSeconds, entity.EntityId, dt);
                    heldEntity = entity.EntityId;
                    if (flag2)
                    {
                        chew.Begin(entityPlayer);
                    }
                    if (flag2 & flag)
                    {
                        client.SendPacket(new OrcRendRequest
                        {
                            EntityId = heldEntity,
                            Begin = true
                        });
                    }
                    if (OrcRendRules.HoldReached(heldSeconds, config.RendHoldSeconds))
                    {
                        sent = true;
                        chew.End();
                        client.SendPacket(new OrcRendRequest
                        {
                            EntityId = heldEntity
                        });
                    }
                    return;
                }
            }
            heldEntity = 0L;
            heldSeconds = 0.0;
            chew.End();
        }
    }

    private bool IsChordHeld(KeyCombination mapping)
    {
        bool[] keyboardKeyStateRaw = capi.Input.KeyboardKeyStateRaw;
        if (keyboardKeyStateRaw[mapping.KeyCode])
        {
            return OrcRendRules.ChordMatches(keyboardKeyStateRaw[1] || keyboardKeyStateRaw[2], keyboardKeyStateRaw[3] || keyboardKeyStateRaw[4], keyboardKeyStateRaw[5] || keyboardKeyStateRaw[6], mapping.Shift, mapping.Ctrl, mapping.Alt);
        }
        return false;
    }

    private void OnDone(OrcRendDone done)
    {
        if (capi != null)
        {
            capi.World.PlaySoundAt(EatSound, done.X, done.Y, done.Z, null, randomizePitch: true, 16f);
        }
    }

    private void OnRequest(IServerPlayer player, OrcRendRequest request)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entity = player.Entity;
        if (sapi == null || config == null || !config.EnableRend || entity == null || !entity.Alive || !RaceFeedbackModSystem.HasBehaviorState(entity))
        {
            return;
        }
        PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
        if (behavior == null || behavior.Race != PlayerRace.Orc)
        {
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        bool enableOrcRendBySize = config.EnableOrcRendBySize;
        if (request.Begin)
        {
            if (enableOrcRendBySize)
            {
                holds[player.PlayerUID] = (request.EntityId, elapsedMilliseconds);
            }
            return;
        }
        if (lastRend.TryGetValue(player.PlayerUID, out var value) && (double)(elapsedMilliseconds - value + config.RendRepeatSlackMs) < config.RendHoldSeconds * 1000.0)
        {
            Refuse(player, "rend repeated before the hold time", "rend-again");
            return;
        }
        if (enableOrcRendBySize)
        {
            bool flag = holds.TryGetValue(player.PlayerUID, out (long, long) value2);
            holds.Remove(player.PlayerUID);
            if (!flag || value2.Item1 != request.EntityId || !OrcRendRules.HoldServed(elapsedMilliseconds - value2.Item2, config.RendHoldSeconds, config.RendHoldSlackMs))
            {
                Refuse(player, "hold missing, on another target or too short");
                return;
            }
        }
        Entity entityById = sapi.World.GetEntityById(request.EntityId);
        EntityBehaviorHarvestable entityBehaviorHarvestable = entityById?.GetBehavior<EntityBehaviorHarvestable>();
        if (entityById == null || entityBehaviorHarvestable == null)
        {
            Refuse(player, "no harvestable target");
            return;
        }
        if (entityById.Alive)
        {
            Refuse(player, "target is alive");
            return;
        }
        if (entityById is EntityPlayer)
        {
            Refuse(player, "target is a player");
            return;
        }
        if (entityById.Pos.Dimension != entity.Pos.Dimension)
        {
            Refuse(player, "target in another dimension");
            return;
        }
        if (!InReach(entity, entityById, config.RendReach))
        {
            Refuse(player, "target out of reach");
            return;
        }
        bool flag2 = OrcSharedCarcass.Enabled(config);
        bool flag3 = flag2 && OrcSharedCarcass.IsHeld(entityById);
        if (flag3 && OrcSharedCarcass.HasFed(entityById, player.PlayerUID))
        {
            Refuse(player, "already fed from this held carcass");
            return;
        }
        if (entityBehaviorHarvestable.IsHarvested && !flag3)
        {
            Refuse(player, "carcass already harvested", "rend-empty");
            return;
        }
        if (!OrcRendRules.IsFresh(HoursDead(entityById), sapi.World.Calendar.SpeedOfTime * sapi.World.Calendar.CalendarSpeedMul, config.RendFreshMinutes))
        {
            Refuse(player, "carcass too old", "rend-stale");
            return;
        }
        int num = BandOf(entity, config);
        Vec2f collisionBoxSize = entityById.Properties.CollisionBoxSize;
        double volume = OrcRendRules.BodyVolume(collisionBoxSize.X, collisionBoxSize.Y);
        if (OrcRendRules.RequiredBand(volume, config.RendLeanMaxVolume, config.RendStandardMaxVolume) > num)
        {
            Refuse(player, "carcass too big for the current band", "rend-toobig");
            return;
        }
        double num2 = OrcRendRules.BloodScale(volume, config.RendStandardMaxVolume, config.RendBloodScaleMin, config.RendBloodScaleMax);
        double num3 = 0.0;
        List<ItemStack> list = new List<ItemStack>();
        if (!enableOrcRendBySize)
        {
            entityBehaviorHarvestable.GenerateDrops(player);
            foreach (ItemSlot item in entityBehaviorHarvestable.Inventory)
            {
                ItemStack itemstack = item.Itemstack;
                FoodNutritionProperties foodNutritionProperties = itemstack?.Collectible.GetNutritionProperties(sapi.World, itemstack, entity);
                if (itemstack != null && foodNutritionProperties != null && foodNutritionProperties.FoodCategory == EnumFoodCategory.Protein)
                {
                    int num4 = OrcRendRules.KeptCount(itemstack.StackSize, config.RendMeatKeptFraction);
                    num3 += (double)(foodNutritionProperties.Satiety * (float)(itemstack.StackSize - num4));
                    if (num4 != 0)
                    {
                        ItemStack itemStack = itemstack.Clone();
                        itemStack.StackSize = num4;
                        list.Add(itemStack);
                    }
                }
            }
            if (num3 <= 0.0 && list.Count == 0)
            {
                Refuse(player, "carcass has no protein", "rend-empty");
                return;
            }
        }
        flag2 = flag2 && OrcCarcassRules.SharedPath(flag3, (!flag3) ? CountOtherOrcsNear(entity, entityById, config) : 0);
        entityById.WatchedAttributes.SetBool("harvested", value: true);
        foreach (ItemSlot item2 in entityBehaviorHarvestable.Inventory)
        {
            if (!item2.Empty)
            {
                item2.Itemstack = null;
                item2.MarkDirty();
            }
        }
        sapi.World.BlockAccessor.GetChunkAtBlockPos(entityById.Pos.AsBlockPos)?.MarkModified();
        float num5 = (enableOrcRendBySize ? OrcRendRules.BodySaturation(volume, config.RendSatietyPerVolume, config.RendMaxSaturation) : OrcRendRules.EatenSaturation(num3, config.RendSaturationFactor, config.RendMaxSaturation));
        if (flag2)
        {
            num5 = OrcCarcassRules.SharedSaturation(num5, IsLargestPresent(entity, entityById, config), config.OrcSharedCarcassOtherShare);
        }
        if (num5 > 0f)
        {
            entity.ReceiveSaturation(num5, EnumFoodCategory.Protein);
        }
        foreach (ItemStack item3 in list)
        {
            if (!player.InventoryManager.TryGiveItemstack(item3, slotNotifyEffect: true))
            {
                sapi.World.SpawnItemEntity(item3, entity.Pos.XYZ);
            }
        }
        lastRend[player.PlayerUID] = elapsedMilliseconds;
        if (enableOrcRendBySize)
        {
            entity.WatchedAttributes.SetLong("rf-orc-rend-at", OrcState.NowMs);
            entity.WatchedAttributes.SetLong("rf-orc-frenzy-until", 0L);
        }
        Vec3d vec3d = entityById.Pos.XYZ.Add(0.0, entityById.CollisionBox.Y2 / 2f, 0.0);
        if (config.EnableRendBloodBurst)
        {
            SpawnBloodBurst(vec3d, num2, config);
        }
        bloodDecals?.Paint(vec3d, num2);
        if (downedInstalled && config.EnableRendSplatterSound && num2 >= config.RendSplatterSoundMinScale)
        {
            sapi.World.PlaySoundAt(SplatterSound, vec3d.X, vec3d.Y, vec3d.Z, null, randomizePitch: true, 16f);
        }
        server?.SendPacket(new OrcRendDone
        {
            X = vec3d.X,
            Y = vec3d.Y,
            Z = vec3d.Z
        }, player);
        try
        {
            Rent?.Invoke(entity, entityById, num2);
        }
        catch (Exception ex)
        {
            sapi.Logger.Error("[rfmechanics] Orc rend hook failed: {0}", ex);
        }
        if (flag2)
        {
            OrcSharedCarcass.Feed(entityById, player.PlayerUID, config.OrcSharedCarcassSeconds);
            if (OrcSharedCarcass.IsHeld(entityById))
            {
                sapi.ModLoader.GetModSystem<OrcSharedCarcassModSystem>()?.Hold(entityById);
                return;
            }
        }
        entityById.GetBehavior<EntityBehaviorDeadDecay>()?.DecayNow();
    }

    private void Refuse(IServerPlayer player, string reason, string? feedbackKey = null)
    {
        sapi.Logger.Debug("[rfmechanics] Orc rend refused for {0}: {1}", player.PlayerName, reason);
        if (feedbackKey != null)
        {
            RaceFeedbackModSystem.Send(player.Entity, feedbackKey);
        }
    }

    private static int BandOf(EntityPlayer orc, RFMechanicsConfig cfg)
    {
        if (!cfg.EnableBands)
        {
            return 2;
        }
        return (int)(orc.GetBehavior<BandBehavior>()?.CurrentBand ?? BandBehavior.Band.Lean);
    }

    private int CountOtherOrcsNear(EntityPlayer orc, Entity carcass, RFMechanicsConfig cfg)
    {
        double num = cfg.OrcSharedCarcassNearRange * cfg.OrcSharedCarcassNearRange;
        int num2 = 0;
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            EntityPlayer entity = allOnlinePlayers[i].Entity;
            if (entity != null && entity.EntityId != orc.EntityId && entity.Alive && entity.Pos.Dimension == carcass.Pos.Dimension && RaceFeedbackModSystem.HasBehaviorState(entity))
            {
                PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
                if (behavior != null && behavior.Race == PlayerRace.Orc && cfg.OrcSharedCarcassNearRange >= 0.0 && (double)carcass.Pos.SquareDistanceTo(entity.Pos) <= num)
                {
                    num2++;
                }
            }
        }
        return num2;
    }

    private bool IsLargestPresent(EntityPlayer orc, Entity carcass, RFMechanicsConfig cfg)
    {
        List<int> list = new List<int>();
        List<double> list2 = new List<double>();
        List<long> list3 = new List<long>();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            EntityPlayer entity = allOnlinePlayers[i].Entity;
            if (entity != null && entity.Alive && entity.Pos.Dimension == carcass.Pos.Dimension && RaceFeedbackModSystem.HasBehaviorState(entity))
            {
                PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
                if (behavior != null && behavior.Race == PlayerRace.Orc && InReach(entity, carcass, cfg.RendReach))
                {
                    double num = entity.WatchedAttributes.GetFloat("entitySize", 1f);
                    list.Add(BandOf(entity, cfg));
                    list2.Add(num * num * num);
                    list3.Add(entity.EntityId);
                }
            }
        }
        int num2 = OrcCarcassRules.LargestIndex(list.ToArray(), list2.ToArray(), list3.ToArray());
        if (num2 >= 0)
        {
            return list3[num2] == orc.EntityId;
        }
        return true;
    }

    private void SpawnBloodBurst(Vec3d at, double scale, RFMechanicsConfig cfg)
    {
        int[] rendBloodColorRgb = cfg.RendBloodColorRgb;
        int[] array = ((rendBloodColorRgb != null && rendBloodColorRgb.Length >= 3) ? cfg.RendBloodColorRgb : new int[3] { 150, 8, 8 });
        int num = Math.Min((int)Math.Round((double)cfg.RendBloodParticlesBase * scale), cfg.RendBloodParticlesMax);
        if (scale < 0.2)
        {
            num = Math.Max(num, 8);
        }
        double num2 = 0.15 * (1.0 + scale);
        float num3 = (float)(1.5 + 2.0 * scale);
        float y = (float)(1.5 + 2.5 * scale);
        sapi.World.SpawnParticles(new SimpleParticleProperties(num, num, ColorUtil.ToRgba(255, array[0], array[1], array[2]), at.AddCopy(0.0 - num2, 0.0 - num2, 0.0 - num2), at.AddCopy(num2, num2, num2), new Vec3f(0f - num3, -0.5f, 0f - num3), new Vec3f(num3, y, num3), (float)cfg.RendBloodParticleSeconds, 1f, 0.3f, 0.3f));
    }

    private double HoursDead(Entity carcass)
    {
        double totalHours = sapi.World.Calendar.TotalHours;
        EntityBehaviorDeadDecay behavior = carcass.GetBehavior<EntityBehaviorDeadDecay>();
        if (behavior != null)
        {
            return totalHours - behavior.TotalHoursDead;
        }
        double? num = carcass.Attributes.TryGetDouble("rf-rend-deathhours");
        if (num.HasValue)
        {
            return totalHours - num.Value;
        }
        carcass.Attributes.SetDouble("rf-rend-deathhours", totalHours);
        return 0.0;
    }

    internal static bool IsCarcass(Entity? entity)
    {
        if (entity != null && !entity.Alive && !(entity is EntityPlayer))
        {
            return entity.GetBehavior<EntityBehaviorHarvestable>() != null;
        }
        return false;
    }

    internal static bool InReach(EntityPlayer self, Entity carcass, double reach)
    {
        return carcass.CollisionBox.ToDouble().Translate(carcass.Pos.X, carcass.Pos.Y, carcass.Pos.Z).ShortestDistanceFrom(self.Pos.X, self.Pos.Y + self.LocalEyePos.Y, self.Pos.Z) <= reach;
    }

    private void Forget(IServerPlayer player)
    {
        lastRend.Remove(player.PlayerUID);
        holds.Remove(player.PlayerUID);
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
            sapi.Event.UnregisterGameTickListener(bloodedTick);
        }
        bloodDecals?.Dispose();
        chew.Dispose();
        Rent = null;
        base.Dispose();
    }
}
