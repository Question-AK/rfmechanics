using System;
using System.Collections.Generic;
using System.Globalization;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class FrogBogStanceModSystem : ModSystem
{
    private sealed class State
    {
        private readonly FrogBogStanceModSystem owner;

        private readonly IServerPlayer player;

        internal readonly EntityPlayer Self;

        internal EntityBehaviorHealth? Health;

        internal bool Still;

        internal State(FrogBogStanceModSystem owner, IServerPlayer player, EntityPlayer self)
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
            }
            return damage;
        }
    }

    private const string StatSource = "rf-frog-bog";

    private readonly Dictionary<string, State> states = new Dictionary<string, State>();

    private ICoreServerAPI? sapi;

    private ICoreClientAPI? capi;

    private IServerNetworkChannel? serverChannel;

    private IClientNetworkChannel? clientChannel;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private long serverTick;

    private long lastSentMs;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:frog-bog-v1").RegisterMessageType<BogStanceRequest>().RegisterMessageType<BogStanceReply>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        clientChannel = api.Network.GetChannel("rfmechanics:frog-bog-v1").SetMessageHandler<BogStanceReply>(OnReply);
        CommandArgumentParsers parsers = api.ChatCommands.Parsers;
        api.ChatCommands.Create("rfcamo").WithDescription("Override Frog camouflage on this client only: .rfcamo <minAlpha> [tintStrength], or .rfcamo reset.").WithArgs(parsers.OptionalWord("minAlpha|reset"), parsers.OptionalFloat("tintStrength"))
            .HandleWith(Camo);
    }

    private static TextCommandResult Camo(TextCommandCallingArgs args)
    {
        RFMechanicsConfig rFMechanicsConfig = RFMechanicsModSystem.Config ?? new RFMechanicsConfig();
        string text = args[0] as string;
        if (text == null || text.Equals("reset", StringComparison.OrdinalIgnoreCase))
        {
            FrogCamouflage.MinAlphaOverride = null;
            FrogCamouflage.TintStrengthOverride = null;
            return TextCommandResult.Success((text == null) ? $"Frog camouflage: minAlpha {Current(FrogCamouflage.MinAlphaOverride, rFMechanicsConfig.FrogCamouflageMinAlpha)}, tintStrength {Current(FrogCamouflage.TintStrengthOverride, rFMechanicsConfig.FrogCamouflageTintStrength)}. Use .rfcamo <minAlpha> [tintStrength] or .rfcamo reset." : $"Frog camouflage overrides cleared: minAlpha {rFMechanicsConfig.FrogCamouflageMinAlpha}, tintStrength {rFMechanicsConfig.FrogCamouflageTintStrength} (config).");
        }
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
        {
            return TextCommandResult.Error("'" + text + "' is not a number or 'reset'.");
        }
        FrogCamouflage.MinAlphaOverride = GameMath.Clamp(result, 0f, 1f);
        if (args.Parsers[1].IsMissing)
        {
            FrogCamouflage.TintStrengthOverride = null;
        }
        else
        {
            FrogCamouflage.TintStrengthOverride = GameMath.Clamp((float)args[1], 0f, 1f);
        }
        return TextCommandResult.Success($"Frog camouflage on this client: minAlpha {FrogCamouflage.MinAlphaOverride}, tintStrength {Current(FrogCamouflage.TintStrengthOverride, rFMechanicsConfig.FrogCamouflageTintStrength)}. Not saved.");
    }

    private static string Current(float? overrideValue, double configValue)
    {
        if (overrideValue.HasValue)
        {
            return $"{overrideValue.Value} (override)";
        }
        return $"{configValue} (config)";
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
            api.Logger.Warning("[rfmechanics] Bog stance using defaults: {0}", ex.Message);
        }
        serverChannel = api.Network.GetChannel("rfmechanics:frog-bog-v1").SetMessageHandler<BogStanceRequest>(OnRequest);
        api.Event.PlayerDisconnect += Detach;
        api.Event.PlayerDeath += Death;
        api.Event.OnPlayerInteractEntity += OnInteractEntity;
        serverTick = api.Event.RegisterGameTickListener(Tick, 250);
    }

    internal bool TryToggle(ICoreClientAPI api)
    {
        EntityPlayer entityPlayer = api.World.Player?.Entity;
        if (entityPlayer != null)
        {
            IClientNetworkChannel? clientNetworkChannel = clientChannel;
            if (clientNetworkChannel != null && clientNetworkChannel.Connected)
            {
                long elapsedMilliseconds = api.World.ElapsedMilliseconds;
                if (elapsedMilliseconds - lastSentMs < (RFMechanicsModSystem.Config?.FrogBogToggleDebounceMs ?? 200))
                {
                    return true;
                }
                lastSentMs = elapsedMilliseconds;
                clientChannel.SendPacket(new BogStanceRequest
                {
                    Active = !FrogBogStance.IsActive(entityPlayer)
                });
                return true;
            }
        }
        return false;
    }

    private void OnReply(BogStanceReply reply)
    {
        capi?.ModLoader.GetModSystem<RaceFeedbackModSystem>().Bog(reply.Active);
    }

    private bool Eligible(EntityPlayer self)
    {
        if (config.EnableFrogBogStance && self.Alive)
        {
            PlayerRaceBehavior? behavior = self.GetBehavior<PlayerRaceBehavior>();
            if (behavior == null)
            {
                return false;
            }
            return behavior.Race == PlayerRace.Frog;
        }
        return false;
    }

    private void OnRequest(IServerPlayer player, BogStanceRequest request)
    {
        EntityPlayer entity = player.Entity;
        if (entity != null && RaceFeedbackModSystem.HasBehaviorState(entity) && Eligible(entity))
        {
            if (!request.Active)
            {
                End(player);
                return;
            }
            entity.WatchedAttributes.SetBool("rfmechanics:bog", value: true);
            Apply(player, entity);
            Send(player, active: true);
        }
    }

    private void Tick(float _)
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
            if (!RaceFeedbackModSystem.HasBehaviorState(entity) || !FrogBogStance.IsActive(entity) || !Eligible(entity))
            {
                if (states.ContainsKey(serverPlayer.PlayerUID))
                {
                    Detach(serverPlayer);
                }
                continue;
            }
            State state = Apply(serverPlayer, entity);
            entity.Controls.Sprint = false;
            bool flag = !entity.Controls.TriesToMove && !entity.Controls.Jump;
            if (flag != state.Still)
            {
                state.Still = flag;
                if (flag)
                {
                    entity.Stats.Set("animalSeekingRange", "rf-frog-bog", (float)config.FrogBogSeekingRangeDelta);
                }
                else
                {
                    entity.Stats.Remove("animalSeekingRange", "rf-frog-bog");
                }
            }
            bool flag2 = config.EnableFrogCamouflage && entity.Controls.HandUse == EnumHandInteract.None && !entity.Controls.LeftMouseDown && !entity.Controls.RightMouseDown;
            bool flag3 = flag & flag2;
            bool held = (!flag3 & flag2) && entity.Controls.Sneak && !entity.Controls.Jump;
            SetCamouflage(entity, flag3, held);
        }
    }

    private static void SetCamouflage(EntityPlayer self, bool hidden, bool held = false)
    {
        if (FrogBogStance.IsCamouflaged(self) != hidden)
        {
            self.WatchedAttributes.SetBool("rfmechanics:bogcamo", hidden);
        }
        if (FrogBogStance.IsCamouflageHeld(self) != held)
        {
            self.WatchedAttributes.SetBool("rfmechanics:bogcamohold", held);
        }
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
        self.Stats.Set("walkspeed", "rf-frog-bog", (float)config.FrogBogWalkSpeedDelta);
        states[player.PlayerUID] = value;
        return value;
    }

    private void End(IServerPlayer player)
    {
        Detach(player);
        EntityPlayer entity = player.Entity;
        if (entity != null && FrogBogStance.IsActive(entity))
        {
            entity.WatchedAttributes.SetBool("rfmechanics:bog", value: false);
            Send(player, active: false);
        }
    }

    private void Detach(IServerPlayer player)
    {
        RemoveStats(player.Entity);
        EntityPlayer entity = player.Entity;
        if (entity != null)
        {
            SetCamouflage(entity, hidden: false);
        }
        if (states.Remove(player.PlayerUID, out State value))
        {
            RemoveStats(value.Self);
            SetCamouflage(value.Self, hidden: false);
            if (value.Health != null)
            {
                value.Health.onDamaged -= value.OnDamaged;
            }
        }
    }

    private static void RemoveStats(EntityPlayer? self)
    {
        if (self?.Stats != null)
        {
            self.Stats.Remove("walkspeed", "rf-frog-bog");
            self.Stats.Remove("animalSeekingRange", "rf-frog-bog");
        }
    }

    private void Death(IServerPlayer player, DamageSource _)
    {
        End(player);
    }

    private void OnInteractEntity(Entity target, IPlayer byPlayer, ItemSlot slot, Vec3d hitPosition, int mode, ref EnumHandling handling)
    {
        if (mode == 0 && byPlayer is IServerPlayer serverPlayer && states.ContainsKey(serverPlayer.PlayerUID))
        {
            End(serverPlayer);
        }
    }

    private void Send(IServerPlayer player, bool active)
    {
        serverChannel?.SendPacket(new BogStanceReply
        {
            Active = active
        }, player);
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(serverTick);
            sapi.Event.PlayerDisconnect -= Detach;
            sapi.Event.PlayerDeath -= Death;
            sapi.Event.OnPlayerInteractEntity -= OnInteractEntity;
            foreach (State value in states.Values)
            {
                RemoveStats(value.Self);
                if (value.Health != null)
                {
                    value.Health.onDamaged -= value.OnDamaged;
                }
            }
        }
        states.Clear();
        base.Dispose();
    }
}
