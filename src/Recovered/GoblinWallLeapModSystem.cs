using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GoblinWallLeapModSystem : ModSystem
{
    private const string Channel = "rfmechanics:goblin-wall-leap-v1";

    private const long PendingTimeoutMs = 1000L;

    private const string CatchLedgeHanging = "catchledge:hanging";

    private const string CrawlAndDiveCrawling = "crawlanddive:crawling";

    private ICoreClientAPI? capi;

    private ICoreServerAPI? sapi;

    private IClientNetworkChannel? clientChannel;

    private IServerNetworkChannel? serverChannel;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private int seq;

    private bool pending;

    private long requestMs;

    private bool hasLeapt;

    private long lastLeapMs;

    private double localCooldownSeconds;

    private readonly Dictionary<string, long> lastGrantMs = new Dictionary<string, long>();

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:goblin-wall-leap-v1").RegisterMessageType<GoblinWallLeapRequest>().RegisterMessageType<GoblinWallLeapGrant>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        clientChannel = api.Network.GetChannel("rfmechanics:goblin-wall-leap-v1").SetMessageHandler<GoblinWallLeapGrant>(OnGrant);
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
            api.Logger.Warning("[rfmechanics] Goblin wall leap using defaults: {0}", ex.Message);
        }
        serverChannel = api.Network.GetChannel("rfmechanics:goblin-wall-leap-v1").SetMessageHandler<GoblinWallLeapRequest>(OnRequest);
    }

    internal bool TryPress(ICoreClientAPI api)
    {
        RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
        if (rFMechanicsConfig != null && rFMechanicsConfig.EnableGoblinWallLeap)
        {
            IClientNetworkChannel? clientNetworkChannel = clientChannel;
            if (clientNetworkChannel != null && clientNetworkChannel.Connected)
            {
                EntityPlayer entityPlayer = api.World.Player?.Entity;
                if (entityPlayer == null || !Applies(entityPlayer) || !ModifiersMatchBinding(api))
                {
                    return false;
                }
                long elapsedMilliseconds = api.World.ElapsedMilliseconds;
                if (pending && elapsedMilliseconds - requestMs < 1000)
                {
                    return true;
                }
                if (!GoblinWallLeapRules.OffCooldown(hasLeapt, lastLeapMs, elapsedMilliseconds, localCooldownSeconds))
                {
                    return true;
                }
                pending = true;
                requestMs = elapsedMilliseconds;
                clientChannel.SendPacket(new GoblinWallLeapRequest
                {
                    Seq = ++seq
                });
                return true;
            }
        }
        return false;
    }

    private static bool Applies(EntityPlayer self)
    {
        if (GoblinClamberStance.IsActive(self) && Surface(self) == GoblinWallLeapSurface.Wall && !self.WatchedAttributes.GetBool("catchledge:hanging"))
        {
            return !self.WatchedAttributes.GetBool("crawlanddive:crawling");
        }
        return false;
    }

    private static GoblinWallLeapSurface Surface(EntityPlayer self)
    {
        BlockFacing blockFacing = GoblinClimbingPatch.HeldWallFace(self);
        if (blockFacing != null)
        {
            return GoblinWallLeapRules.Classify(hasFace: true, blockFacing.Normali.X, blockFacing.Normali.Y, blockFacing.Normali.Z);
        }
        return GoblinWallLeapRules.Classify(hasFace: false, 0, 0, 0);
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

    private void OnGrant(GoblinWallLeapGrant received)
    {
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (entityPlayer != null && received.Seq == seq)
        {
            pending = false;
            if (received.Allowed)
            {
                long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
                hasLeapt = true;
                lastLeapMs = elapsedMilliseconds;
                localCooldownSeconds = received.CooldownSeconds;
                GoblinWallLeapRules.Impulse(capi.Input.MouseYaw, GoblinWallLeapRules.ElevationFromPitch(entityPlayer.Pos.Pitch), received.Up, received.Forward, received.PitchUpRange, received.MaxPitchDegrees, out var x, out var y, out var z);
                GoblinClimbingPatch.ReleaseGrip(entityPlayer, elapsedMilliseconds + received.GripReleaseMs);
                entityPlayer.Controls.IsClimbing = false;
                entityPlayer.ClimbingOnFace = null;
                entityPlayer.Pos.Motion.Set(x, y, z);
            }
        }
    }

    private void OnRequest(IServerPlayer player, GoblinWallLeapRequest request)
    {
        if (sapi == null)
        {
            return;
        }
        EntityPlayer entity = player.Entity;
        if (entity != null)
        {
            GoblinWallLeapGrant goblinWallLeapGrant = new GoblinWallLeapGrant
            {
                Seq = request.Seq
            };
            long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
            bool hasLast = lastGrantMs.TryGetValue(player.PlayerUID, out var value);
            if (GoblinWallLeapRules.Check(config.EnableGoblinWallLeap, RaceTraits.HasTrait(player, config.GoblinTraitCode), GoblinClamberStance.IsActive(entity), Surface(entity), entity.Alive, entity.Swimming, entity.MountedOn != null, GoblinWallLeapRules.OffCooldown(hasLast, value, elapsedMilliseconds, config.GoblinWallLeapCooldownSeconds)) == GoblinWallLeapRefusal.None)
            {
                lastGrantMs[player.PlayerUID] = elapsedMilliseconds;
                GoblinClimbingPatch.ReleaseGrip(entity, elapsedMilliseconds + config.GoblinWallLeapGripReleaseMs);
                sapi.ModLoader.GetModSystem<GoblinDropStrikeModSystem>()?.GrantLeapWindow(entity, config.GoblinWallLeapStrikeWindowSeconds);
                goblinWallLeapGrant.Allowed = true;
                goblinWallLeapGrant.Up = (float)config.GoblinWallLeapUp;
                goblinWallLeapGrant.Forward = (float)config.GoblinWallLeapForward;
                goblinWallLeapGrant.PitchUpRange = (float)config.GoblinWallLeapPitchUpRange;
                goblinWallLeapGrant.MaxPitchDegrees = (float)config.GoblinWallLeapMaxPitchDegrees;
                goblinWallLeapGrant.GripReleaseMs = config.GoblinWallLeapGripReleaseMs;
                goblinWallLeapGrant.CooldownSeconds = (float)config.GoblinWallLeapCooldownSeconds;
            }
            serverChannel?.SendPacket(goblinWallLeapGrant, player);
        }
    }
}
