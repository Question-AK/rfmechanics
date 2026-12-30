using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class OrcRoarClient : ModSystem
{
    private ICoreClientAPI? capi;

    private IClientNetworkChannel? channel;

    private long pollId;

    private long pressedMs;

    private bool chordBroken;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        channel = api.Network.GetChannel("rfmechanics:orc-roar-v1");
        channel.SetMessageHandler<OrcRoarFar>(OnFar);
    }

    internal bool OnRaceKeyDown()
    {
        if (capi != null)
        {
            IClientNetworkChannel? clientNetworkChannel = channel;
            if (clientNetworkChannel != null && clientNetworkChannel.Connected)
            {
                RFMechanicsConfig? config = RFMechanicsModSystem.Config;
                if (config != null && config.EnableOrcRoar)
                {
                    IClientPlayer player = capi.World.Player;
                    if (player != null && player.Entity?.GetBehavior<PlayerRaceBehavior>()?.Race == PlayerRace.Orc)
                    {
                        if (pollId != 0L)
                        {
                            return true;
                        }
                        if (!capi.Input.HotKeys.TryGetValue("rfraceability", out var value) || !IsChordHeld(value.CurrentMapping))
                        {
                            return false;
                        }
                        pressedMs = capi.World.ElapsedMilliseconds;
                        chordBroken = false;
                        pollId = capi.Event.RegisterGameTickListener(PollTick, 20);
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private void PollTick(float dt)
    {
        if (capi == null)
        {
            return;
        }
        bool flag = capi.Input.HotKeys.TryGetValue("rfraceability", out var value);
        if (flag && capi.Input.KeyboardKeyStateRaw[value.CurrentMapping.KeyCode])
        {
            if (!IsChordHeld(value.CurrentMapping))
            {
                chordBroken = true;
            }
            return;
        }
        capi.Event.UnregisterGameTickListener(pollId);
        pollId = 0L;
        long heldMs = capi.World.ElapsedMilliseconds - pressedMs;
        if (flag && OrcRoarRules.IsTap(!chordBroken, heldMs, RFMechanicsModSystem.Config?.OrcRoarTapMs ?? 400))
        {
            channel?.SendPacket(new OrcRoarRequest
            {
                Tap = true
            });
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

    private void OnFar(OrcRoarFar far)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (capi != null && config != null && entityPlayer != null)
        {
            Vec3d vec3d = entityPlayer.Pos.XYZ.Add(0.0, entityPlayer.LocalEyePos.Y, 0.0);
            double distance = vec3d.DistanceTo(new Vec3d(far.X, far.Y, far.Z));
            double[] array = OrcRoarRules.FarPoint(vec3d.X, vec3d.Y, vec3d.Z, far.X, far.Y, far.Z, config.OrcRoarFarPlayDistance);
            double num = OrcRoarRules.FarVolume(distance, config.OrcRoarNearRange, config.OrcRoarFarRange, config.OrcRoarFarMinVolume);
            OrcSoundPlayback.Play(capi, OrcRoarLayers.For(config.OrcRoarVersion), new Vec3d(array[0], array[1], array[2]), (float)OrcVoiceRules.StepPitch(config.OrcRoarPitchByStep, far.Step), (float)num, (float)config.OrcRoarNearRange);
        }
    }

    public override void Dispose()
    {
        if (pollId != 0L)
        {
            capi?.Event.UnregisterGameTickListener(pollId);
        }
        pollId = 0L;
        capi = null;
    }
}
