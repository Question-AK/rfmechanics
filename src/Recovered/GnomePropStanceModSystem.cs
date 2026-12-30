using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class GnomePropStanceModSystem : ModSystem
{
    private sealed class State
    {
        private readonly GnomePropStanceModSystem owner;

        private readonly IServerPlayer player;

        internal readonly EntityPlayer Self;

        internal EntityBehaviorHealth? Health;

        internal bool Still;

        internal double PaidSeconds;

        internal State(GnomePropStanceModSystem owner, IServerPlayer player, EntityPlayer self)
        {
            this.owner = owner;
            this.player = player;
            Self = self;
        }

        internal float OnDamaged(float damage, DamageSource source)
        {
            if (damage > 0f && source.Type != EnumDamageType.Heal)
            {
                owner.End(player);
                GnomeBurst.TryStart(player);
            }
            return damage;
        }

        internal void OnAction(EnumEntityAction action, bool on, ref EnumHandling handled)
        {
            if (on && Breaks(Self.Controls))
            {
                owner.End(player);
            }
        }
    }

    private const string StatSource = "rf-gnome-prop";

    private const long ToggleDebounceMs = 200L;

    private readonly Dictionary<string, State> states = new Dictionary<string, State>();

    private ICoreServerAPI? sapi;

    private IClientNetworkChannel? clientChannel;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private long serverTick;

    private long lastSentMs;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:gnome-prop-v1").RegisterMessageType<GnomePropRequest>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        clientChannel = api.Network.GetChannel("rfmechanics:gnome-prop-v1");
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        try
        {
            config = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Gnome prop stance using defaults: {0}", ex.Message);
        }
        api.Network.GetChannel("rfmechanics:gnome-prop-v1").SetMessageHandler<GnomePropRequest>(OnRequest);
        api.Event.PlayerDisconnect += Detach;
        api.Event.PlayerDeath += Death;
        serverTick = api.Event.RegisterGameTickListener(Tick, 250);
    }

    internal bool TryToggle(ICoreClientAPI api)
    {
        IClientPlayer player = api.World.Player;
        EntityPlayer entityPlayer = player?.Entity;
        if (player != null && entityPlayer != null)
        {
            IClientNetworkChannel? clientNetworkChannel = clientChannel;
            if (clientNetworkChannel != null && clientNetworkChannel.Connected)
            {
                long elapsedMilliseconds = api.World.ElapsedMilliseconds;
                if (elapsedMilliseconds - lastSentMs < 200)
                {
                    return true;
                }
                lastSentMs = elapsedMilliseconds;
                if (GnomePropStance.IsActive(entityPlayer))
                {
                    clientChannel.SendPacket(new GnomePropRequest
                    {
                        Active = false
                    });
                    return true;
                }
                BlockSelection currentBlockSelection = player.CurrentBlockSelection;
                AssetLocation assetLocation = ((currentBlockSelection == null) ? null : api.World.BlockAccessor.GetBlock(currentBlockSelection.Position).Code);
                if (currentBlockSelection == null || assetLocation == null)
                {
                    GnomeCharm.LogRefusal(player, "prop stance", (currentBlockSelection == null) ? "no aim" : "no code");
                    api.World.PlaySoundAt(GnomeCharm.DullSound, entityPlayer, null, randomizePitch: false, 8f, 0.4f);
                    return true;
                }
                clientChannel.SendPacket(new GnomePropRequest
                {
                    Active = true,
                    X = currentBlockSelection.Position.X,
                    Y = currentBlockSelection.Position.Y,
                    Z = currentBlockSelection.Position.Z,
                    Code = assetLocation.ToString()
                });
                return true;
            }
        }
        return false;
    }

    private static bool Eligible(EntityPlayer self)
    {
        if (self.Alive)
        {
            return GnomeTrickModSystem.IsGnome(self);
        }
        return false;
    }

    private void OnRequest(IServerPlayer player, GnomePropRequest request)
    {
        EntityPlayer entity = player.Entity;
        if (entity == null || !RaceFeedbackModSystem.HasBehaviorState(entity))
        {
            return;
        }
        if (GnomePropStance.IsActive(entity))
        {
            End(player);
        }
        else if (request.Active && Eligible(entity))
        {
            string text = ((!GnomeCharm.CanSpend(player, config.GnomePropCharmCost, config)) ? "charm" : AimedBlockRefusal(player, entity, request));
            if (text != null)
            {
                GnomeCharm.LogRefusal(player, "prop stance", text);
                GnomeCharm.PlayDull(player);
            }
            else if (GnomeCharm.TrySpend(player, config.GnomePropCharmCost, config))
            {
                SetProp(entity, request.Code);
                Apply(player, entity).PaidSeconds = 0.0;
            }
        }
    }

    private string? AimedBlockRefusal(IServerPlayer player, EntityPlayer self, GnomePropRequest request)
    {
        BlockPos blockPos = new BlockPos(request.X, request.Y, request.Z, self.Pos.Dimension);
        Block block = self.World.BlockAccessor.GetBlock(blockPos);
        if (block.Code == null || block.Code.ToString() != request.Code)
        {
            return "block mismatch";
        }
        double num = player.WorldData.PickingRange + 1f;
        Vec3d vec3d = new Vec3d(self.Pos.X, self.Pos.InternalY + self.LocalEyePos.Y, self.Pos.Z);
        Vec3d pos = new Vec3d((double)blockPos.X + 0.5, (double)blockPos.InternalY + 0.5, (double)blockPos.Z + 0.5);
        if ((double)vec3d.SquareDistanceTo(pos) > num * num)
        {
            return "out of range";
        }
        if (!Disguisable(block, config.GnomePropDenyBlocks))
        {
            return "not disguisable";
        }
        return null;
    }

    internal static bool Disguisable(Block block, string[] denyBlocks)
    {
        if (block.EntityClass != null || block is BlockMicroBlock)
        {
            return false;
        }
        if (block.DrawType != EnumDrawType.JSON && block.DrawType != EnumDrawType.Cube)
        {
            return false;
        }
        for (int i = 0; i < denyBlocks.Length; i++)
        {
            if (WildcardUtil.Match(new AssetLocation(denyBlocks[i]), block.Code))
            {
                return false;
            }
        }
        return true;
    }

    private static bool Breaks(EntityControls controls)
    {
        if (!controls.Jump && !controls.LeftMouseDown && !controls.RightMouseDown && controls.HandUse == EnumHandInteract.None)
        {
            if (controls.Sprint)
            {
                return controls.TriesToMove;
            }
            return false;
        }
        return true;
    }

    private void Tick(float dt)
    {
        if (sapi == null)
        {
            return;
        }
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (!(allOnlinePlayers[i] is IServerPlayer { Entity: { } entity } serverPlayer))
            {
                continue;
            }
            if (!RaceFeedbackModSystem.HasBehaviorState(entity) || !GnomePropStance.IsActive(entity) || !Eligible(entity))
            {
                if (states.ContainsKey(serverPlayer.PlayerUID))
                {
                    Detach(serverPlayer);
                }
                continue;
            }
            State state = Apply(serverPlayer, entity);
            if (Breaks(entity.Controls))
            {
                End(serverPlayer);
                continue;
            }
            state.PaidSeconds += dt;
            if (state.PaidSeconds >= config.GnomePropCostSeconds)
            {
                state.PaidSeconds -= config.GnomePropCostSeconds;
                if (!GnomeCharm.TrySpend(serverPlayer, config.GnomePropCharmCost, config))
                {
                    End(serverPlayer);
                    continue;
                }
            }
            bool flag = !entity.Controls.TriesToMove;
            if (flag != state.Still)
            {
                state.Still = flag;
                if (flag)
                {
                    entity.Stats.Set("animalSeekingRange", "rf-gnome-prop", (float)config.FrogBogSeekingRangeDelta);
                }
                else
                {
                    entity.Stats.Remove("animalSeekingRange", "rf-gnome-prop");
                }
            }
        }
    }

    private static void SetProp(EntityPlayer self, string? blockCode)
    {
        ITreeAttribute orAddTreeAttribute = self.WatchedAttributes.GetOrAddTreeAttribute("rfmechanics:prop");
        orAddTreeAttribute.SetBool("active", blockCode != null);
        if (blockCode != null)
        {
            orAddTreeAttribute.SetString("block", blockCode);
        }
        else
        {
            orAddTreeAttribute.RemoveAttribute("block");
        }
        self.WatchedAttributes.MarkPathDirty("rfmechanics:prop");
    }

    private State Apply(IServerPlayer player, EntityPlayer self)
    {
        if (states.TryGetValue(player.PlayerUID, out State value) && value.Self == self)
        {
            return value;
        }
        Detach(player);
        value = new State(this, player, self)
        {
            Health = self.GetBehavior<EntityBehaviorHealth>()
        };
        if (value.Health != null)
        {
            value.Health.onDamaged += value.OnDamaged;
        }
        player.InWorldAction += value.OnAction;
        self.Stats.Set("walkspeed", "rf-gnome-prop", config.GnomePropWalkFactor - 1f);
        states[player.PlayerUID] = value;
        return value;
    }

    private void End(IServerPlayer player)
    {
        Detach(player);
        EntityPlayer entity = player.Entity;
        if (entity != null && GnomePropStance.IsActive(entity))
        {
            SetProp(entity, null);
            BlockFalseWall.Puff(entity.World, entity.Pos.AsBlockPos);
        }
    }

    private void Detach(IServerPlayer player)
    {
        RemoveStats(player.Entity);
        if (states.Remove(player.PlayerUID, out State value))
        {
            RemoveStats(value.Self);
            if (value.Health != null)
            {
                value.Health.onDamaged -= value.OnDamaged;
            }
            player.InWorldAction -= value.OnAction;
        }
    }

    private static void RemoveStats(EntityPlayer? self)
    {
        if (self?.Stats != null)
        {
            self.Stats.Remove("walkspeed", "rf-gnome-prop");
            self.Stats.Remove("animalSeekingRange", "rf-gnome-prop");
        }
    }

    private void Death(IServerPlayer player, DamageSource _)
    {
        End(player);
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(serverTick);
            sapi.Event.PlayerDisconnect -= Detach;
            sapi.Event.PlayerDeath -= Death;
            foreach (KeyValuePair<string, State> state in states)
            {
                RemoveStats(state.Value.Self);
                if (state.Value.Health != null)
                {
                    state.Value.Health.onDamaged -= state.Value.OnDamaged;
                }
                if (sapi.World.PlayerByUid(state.Key) is IServerPlayer serverPlayer)
                {
                    serverPlayer.InWorldAction -= state.Value.OnAction;
                }
            }
        }
        states.Clear();
        base.Dispose();
    }
}
