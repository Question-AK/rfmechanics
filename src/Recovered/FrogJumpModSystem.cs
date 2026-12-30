using System;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class FrogJumpModSystem : ModSystem
{
    internal const int Run = 1;

    internal const int Crouch = 2;

    private const string Channel = "rfmechanics:frog-jump-v1";

    private const string RunChargeAnim = "rffroglean";

    private const string CrouchChargeAnim = "rffrogsquat";

    private const string LeapAnim = "rffrogleap";

    private const string HodThirstTree = "thirst";

    private const string HodCurrentThirst = "currentThirst";

    private const long LeapMaxMs = 5000L;

    private const long LeapNoTakeoffMs = 300L;

    internal static FrogJumpModSystem? Client;

    internal static volatile Entity? CrouchLeaper;

    internal static volatile bool CrouchLeaperAirborne;

    private ICoreClientAPI? capi;

    private IServerNetworkChannel? serverChannel;

    private IClientNetworkChannel? clientChannel;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private long clientTick;

    private int charging;

    private int chargeSeq;

    private long chargeStartMs;

    private FrogJumpGrant? grant;

    private bool spaceWasDown;

    private bool raceKeyWasDown;

    private long leapStartMs = -1L;

    private bool leapAirborne;

    private FrogJumpGrant? ramp;

    private long rampReleaseMs;

    private float rampTotal;

    private float rampApplied;

    private float rampDirX;

    private float rampDirZ;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:frog-jump-v1").RegisterMessageType<FrogJumpStart>().RegisterMessageType<FrogJumpEnd>()
            .RegisterMessageType<FrogJumpLanded>()
            .RegisterMessageType<FrogJumpGrant>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        Client = this;
        clientChannel = api.Network.GetChannel("rfmechanics:frog-jump-v1").SetMessageHandler<FrogJumpGrant>(OnGrant);
        clientTick = api.Event.RegisterGameTickListener(OnClientTick, 10);
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        try
        {
            config = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Frog jumps using defaults: {0}", ex.Message);
        }
        serverChannel = api.Network.GetChannel("rfmechanics:frog-jump-v1").SetMessageHandler<FrogJumpStart>(OnStart).SetMessageHandler<FrogJumpEnd>(OnEnd)
            .SetMessageHandler<FrogJumpLanded>(OnLanded);
    }

    public override void Dispose()
    {
        capi?.Event.UnregisterGameTickListener(clientTick);
        if (Client == this)
        {
            Client = null;
        }
        CrouchLeaper = null;
    }

    internal void OnControls(EntityControls controls)
    {
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (entityPlayer == null || controls != entityPlayer.Controls)
        {
            return;
        }
        RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
        if (rFMechanicsConfig != null && rFMechanicsConfig.EnableFrogBogStance && FrogBogStance.IsActive(entityPlayer) && IsFrog(entityPlayer))
        {
            controls.Sprint = false;
        }
        bool flag = SpaceKeyDown();
        bool flag2 = flag && !spaceWasDown;
        spaceWasDown = flag;
        if (charging == 2)
        {
            if (!flag)
            {
                Release(entityPlayer);
            }
            else if (!InWorldInput())
            {
                Cancel(entityPlayer);
            }
            else
            {
                Freeze(controls);
            }
        }
        else if (flag2 && charging == 0 && controls.Sneak && MayCharge(entityPlayer))
        {
            Begin(entityPlayer, 2);
            Freeze(controls);
        }
    }

    private static void Freeze(EntityControls controls)
    {
        controls.Jump = false;
        bool flag = (controls.Right = false);
        bool flag3 = (controls.Left = flag);
        bool forward = (controls.Backward = flag3);
        controls.Forward = forward;
    }

    private bool SpaceKeyDown()
    {
        if (capi.Input.HotKeys.TryGetValue("jump", out var value))
        {
            return capi.Input.KeyboardKeyState[value.CurrentMapping.KeyCode];
        }
        return false;
    }

    private bool InWorldInput()
    {
        if (!capi.Input.MouseGrabbed)
        {
            if (capi.Settings.Bool["immersiveMouseMode"])
            {
                return capi.Gui.OpenedGuis.All((GuiDialog gui) => !gui.PrefersUngrabbedMouse);
            }
            return false;
        }
        return true;
    }

    private void OnClientTick(float dt)
    {
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        if (entityPlayer == null)
        {
            return;
        }
        long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
        bool flag = capi.Input.HotKeys.TryGetValue("rfraceability", out var value) && capi.Input.KeyboardKeyStateRaw[value.CurrentMapping.KeyCode];
        bool flag2 = flag && !raceKeyWasDown;
        raceKeyWasDown = flag;
        if (charging != 0 && (!entityPlayer.Alive || entityPlayer.Swimming || entityPlayer.MountedOn != null || !IsFrog(entityPlayer)))
        {
            Cancel(entityPlayer);
        }
        if (charging == 2 && !entityPlayer.OnGround)
        {
            Cancel(entityPlayer);
        }
        if (!entityPlayer.Alive || entityPlayer.Swimming)
        {
            ramp = null;
        }
        if (charging == 1)
        {
            if (!capi.Input.MouseGrabbed)
            {
                Cancel(entityPlayer);
            }
            else if (!flag)
            {
                Release(entityPlayer);
            }
        }
        else if (((charging == 0) & flag2) && capi.Input.MouseGrabbed && entityPlayer.Controls.Sprint && entityPlayer.Controls.TriesToMove && MayCharge(entityPlayer))
        {
            Begin(entityPlayer, 1);
        }
        TickRamp(entityPlayer, elapsedMilliseconds);
        TickLeap(entityPlayer, elapsedMilliseconds);
        ClearStalePoses(entityPlayer);
    }

    private bool MayCharge(EntityPlayer self)
    {
        RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
        if (rFMechanicsConfig != null && rFMechanicsConfig.EnableFrogChargedJumps)
        {
            IClientNetworkChannel? clientNetworkChannel = clientChannel;
            if (clientNetworkChannel != null && clientNetworkChannel.Connected && self.Alive && IsFrog(self) && self.OnGround && !self.Swimming && self.MountedOn == null && !self.Controls.IsClimbing)
            {
                return !self.Controls.IsFlying;
            }
        }
        return false;
    }

    private static bool IsFrog(EntityPlayer self)
    {
        if (RaceFeedbackModSystem.HasBehaviorState(self))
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

    private void Begin(EntityPlayer self, int kind)
    {
        charging = kind;
        chargeStartMs = capi.World.ElapsedMilliseconds;
        grant = null;
        ramp = null;
        self.StartAnimation((kind == 1) ? "rffroglean" : "rffrogsquat");
        clientChannel?.SendPacket(new FrogJumpStart
        {
            Kind = kind,
            Seq = ++chargeSeq
        });
    }

    private void End(EntityPlayer self, bool launched)
    {
        self.StopAnimation((charging == 1) ? "rffroglean" : "rffrogsquat");
        charging = 0;
        grant = null;
        clientChannel?.SendPacket(new FrogJumpEnd
        {
            Launched = launched
        });
    }

    private void Cancel(EntityPlayer self)
    {
        End(self, launched: false);
    }

    private void Release(EntityPlayer self)
    {
        FrogJumpGrant frogJumpGrant = grant;
        int num = charging;
        bool flag = frogJumpGrant != null && frogJumpGrant.Allowed && self.OnGround && !self.Swimming;
        End(self, flag);
        if (flag)
        {
            long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
            float num2 = (float)(elapsedMilliseconds - chargeStartMs) / 1000f / Math.Max(0.01f, frogJumpGrant.ChargeSeconds);
            float num3 = Math.Min(1f, frogJumpGrant.StartFraction + (1f - frogJumpGrant.StartFraction) * num2);
            float num4 = frogJumpGrant.BaseUp + (frogJumpGrant.FullUp - frogJumpGrant.BaseUp) * num3;
            float num5 = frogJumpGrant.Forward * num3;
            float mouseYaw = capi.Input.MouseYaw;
            float num6 = MathF.Sin(mouseYaw);
            float num7 = MathF.Cos(mouseYaw);
            self.Pos.Motion.Y = num4;
            self.StartAnimation("rffrogleap");
            leapStartMs = elapsedMilliseconds;
            leapAirborne = false;
            if (num == 2)
            {
                self.Pos.Motion.X += num6 * num5;
                self.Pos.Motion.Z += num7 * num5;
                CrouchLeaperAirborne = false;
                CrouchLeaper = self;
            }
            else
            {
                ramp = frogJumpGrant;
                rampReleaseMs = elapsedMilliseconds;
                rampTotal = num5;
                rampApplied = 0f;
                rampDirX = num6;
                rampDirZ = num7;
            }
        }
    }

    private void TickRamp(EntityPlayer self, long now)
    {
        if (ramp == null)
        {
            return;
        }
        long num = now - rampReleaseMs - ramp.ForwardDelayMs;
        if (num > 0)
        {
            float num2 = rampTotal * (1f - MathF.Exp((float)(-num) / (float)Math.Max(1, ramp.ForwardEaseMs)));
            float num3 = num2 - rampApplied;
            if (num3 > 0f)
            {
                self.Pos.Motion.X += rampDirX * num3;
                self.Pos.Motion.Z += rampDirZ * num3;
                rampApplied = num2;
            }
            if (num >= ramp.ForwardMaxMs || rampTotal - rampApplied < 0.001f)
            {
                ramp = null;
            }
        }
    }

    private void TickLeap(EntityPlayer self, long now)
    {
        if (CrouchLeaper != null && (CrouchLeaper != self || self.Swimming || !self.Alive))
        {
            CrouchLeaper = null;
        }
        if (leapStartMs < 0)
        {
            return;
        }
        if (!self.OnGround)
        {
            leapAirborne = true;
        }
        long num = now - leapStartMs;
        bool onGround;
        if (!leapAirborne)
        {
            if (num <= 300)
            {
                goto IL_0072;
            }
            onGround = self.OnGround;
        }
        else
        {
            onGround = self.OnGround;
        }
        if (!onGround)
        {
            goto IL_0072;
        }
        goto IL_008c;
        IL_008c:
        leapStartMs = -1L;
        CrouchLeaper = null;
        self.StopAnimation("rffrogleap");
        clientChannel?.SendPacket(new FrogJumpLanded());
        return;
        IL_0072:
        if (!self.Swimming && self.Alive && num < 5000)
        {
            return;
        }
        goto IL_008c;
    }

    private void ClearStalePoses(EntityPlayer self)
    {
        IAnimationManager animManager = self.AnimManager;
        if (animManager != null)
        {
            if (charging != 1 && animManager.IsAnimationActive("rffroglean"))
            {
                animManager.StopAnimation("rffroglean");
            }
            if (charging != 2 && animManager.IsAnimationActive("rffrogsquat"))
            {
                animManager.StopAnimation("rffrogsquat");
            }
            if (leapStartMs < 0 && animManager.IsAnimationActive("rffrogleap"))
            {
                animManager.StopAnimation("rffrogleap");
            }
        }
    }

    private void OnGrant(FrogJumpGrant received)
    {
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (entityPlayer == null || received.Seq != chargeSeq || charging == 0)
        {
            return;
        }
        if (received.Allowed)
        {
            grant = received;
            return;
        }
        Cancel(entityPlayer);
        if (received.Thirsty)
        {
            RaceFeedbackModSystem.Local(capi, "leap-thirsty");
        }
    }

    private void OnStart(IServerPlayer player, FrogJumpStart request)
    {
        EntityPlayer entity = player.Entity;
        if (entity != null)
        {
            FrogJumpGrant frogJumpGrant = new FrogJumpGrant
            {
                Seq = request.Seq
            };
            bool flag = !config.EnableFrogChargedJumps;
            if (!flag)
            {
                int kind = request.Kind;
                bool flag2 = (uint)(kind - 1) <= 1u;
                flag = !flag2;
            }
            if (flag || !entity.Alive || !IsFrog(entity) || entity.Swimming || !entity.OnGround)
            {
                serverChannel?.SendPacket(frogJumpGrant, player);
                return;
            }
            if ((double?)entity.WatchedAttributes.GetTreeAttribute("thirst")?.TryGetFloat("currentThirst") < config.FrogJumpMinThirst)
            {
                frogJumpGrant.Thirsty = true;
                serverChannel?.SendPacket(frogJumpGrant, player);
                return;
            }
            bool flag3 = request.Kind == 1;
            frogJumpGrant.Allowed = true;
            frogJumpGrant.ChargeSeconds = (float)(flag3 ? config.FrogRunChargeSeconds : config.FrogCrouchChargeSeconds);
            frogJumpGrant.StartFraction = (flag3 ? ((float)config.FrogRunChargeStartFraction) : 0f);
            frogJumpGrant.BaseUp = (float)(flag3 ? config.FrogRunJumpBaseUp : config.FrogCrouchJumpBaseUp);
            frogJumpGrant.FullUp = (float)(flag3 ? config.FrogRunJumpUp : config.FrogCrouchJumpUp);
            frogJumpGrant.Forward = (float)(flag3 ? config.FrogRunJumpForward : config.FrogCrouchJumpForward);
            frogJumpGrant.ForwardDelayMs = config.FrogRunJumpForwardDelayMs;
            frogJumpGrant.ForwardEaseMs = config.FrogRunJumpForwardEaseMs;
            frogJumpGrant.ForwardMaxMs = config.FrogRunJumpForwardMaxMs;
            entity.StartAnimation(flag3 ? "rffroglean" : "rffrogsquat");
            serverChannel?.SendPacket(frogJumpGrant, player);
        }
    }

    private void OnEnd(IServerPlayer player, FrogJumpEnd ended)
    {
        EntityPlayer entity = player.Entity;
        if (entity != null)
        {
            entity.StopAnimation("rffroglean");
            entity.StopAnimation("rffrogsquat");
            if (ended.Launched && IsFrog(entity))
            {
                entity.StartAnimation("rffrogleap");
            }
        }
    }

    private void OnLanded(IServerPlayer player, FrogJumpLanded _)
    {
        player.Entity?.StopAnimation("rffrogleap");
    }
}
