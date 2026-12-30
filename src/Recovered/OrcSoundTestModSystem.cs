using System;
using System.Globalization;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class OrcSoundTestModSystem : ModSystem
{
    private const string Channel = "rfmechanics:orcsound-v1";

    private RFMechanicsConfig serverConfig = new RFMechanicsConfig();

    private bool commandEnabled;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:orcsound-v1").RegisterMessageType<OrcSoundTestSettings>();
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        try
        {
            serverConfig = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Orc sound test command using defaults: {0}", ex.Message);
        }
        IServerNetworkChannel channel = api.Network.GetChannel("rfmechanics:orcsound-v1");
        api.Event.PlayerNowPlaying += (IServerPlayer player) =>
        {
            channel.SendPacket(new OrcSoundTestSettings
            {
                EnableTestCommand = serverConfig.EnableOrcSoundTestCommand
            }, player);
        };
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        api.Network.GetChannel("rfmechanics:orcsound-v1").SetMessageHandler((OrcSoundTestSettings settings) =>
        {
            commandEnabled = settings.EnableTestCommand;
        });
        api.Event.LeaveWorld += () =>
        {
            commandEnabled = false;
        };
        api.ChatCommands.Create("orcsound").WithDescription("Orc sound test: .orcsound <asset or list number> [pitch], .orcsound roar <version> [step 0-3], or .orcsound list").IgnoreAdditionalArgs()
            .HandleWith((TextCommandCallingArgs args) => Play(api, args))
            .BeginSubCommand("list")
            .WithDescription("Print the candidate sounds by group (breath, roar, stomach), numbered, then the roar versions.")
            .HandleWith((TextCommandCallingArgs _) => (!commandEnabled) ? OffReply() : TextCommandResult.Success(string.Join("\n", OrcSoundCandidates.ListLines()) + "\n" + string.Join("\n", OrcRoarLayers.ListLines())))
            .EndSubCommand()
            .BeginSubCommand("roar")
            .WithDescription("Play a layered roar version at yourself: .orcsound roar <version letter, see .orcsound list> [step 0-" + 3 + "].")
            .IgnoreAdditionalArgs()
            .HandleWith((TextCommandCallingArgs args) => PlayRoar(api, args))
            .EndSubCommand();
    }

    private static TextCommandResult OffReply()
    {
        return TextCommandResult.Success("The Orc sound test command is off on this server.");
    }

    private TextCommandResult PlayRoar(ICoreClientAPI api, TextCommandCallingArgs args)
    {
        if (!commandEnabled)
        {
            return OffReply();
        }
        string[] array = (args.RawArgs.PopAll() ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string text = "Usage: .orcsound roar <" + string.Join("|", OrcRoarLayers.Versions) + "> [step 0-" + 3 + "]";
        if (array.Length == 0 || array.Length > 2)
        {
            return TextCommandResult.Success(text);
        }
        if (!OrcRoarLayers.IsKnown(array[0]))
        {
            return TextCommandResult.Error("No roar version " + array[0] + ". " + text);
        }
        int result = 0;
        if (array.Length == 2 && (!int.TryParse(array[1], NumberStyles.None, CultureInfo.InvariantCulture, out result) || result > 3))
        {
            return TextCommandResult.Error($"Step must be a whole number from 0 to {3}.");
        }
        EntityPlayer entityPlayer = api.World.Player?.Entity;
        if (entityPlayer == null)
        {
            return TextCommandResult.Error("No player to play the roar at.");
        }
        float num = OrcRoarLayers.TestStepPitch(result);
        OrcSoundPlayback.Play(api, OrcRoarLayers.For(array[0]), entityPlayer.Pos.XYZ.Add(0.0, entityPlayer.LocalEyePos.Y, 0.0), num, 1f, 32f);
        return TextCommandResult.Success($"Roar {array[0].ToUpperInvariant()} at step {result} (step pitch {num})");
    }

    private TextCommandResult Play(ICoreClientAPI api, TextCommandCallingArgs args)
    {
        if (!commandEnabled)
        {
            return OffReply();
        }
        string[] array = (args.RawArgs.PopAll() ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (array.Length == 0 || array.Length > 2)
        {
            return TextCommandResult.Success("Usage: .orcsound <asset or list number> [pitch], .orcsound roar <version> [step 0-3], or .orcsound list");
        }
        if (!OrcSoundCandidates.TryResolve(array[0], out string asset, out string error))
        {
            return TextCommandResult.Error(error);
        }
        float pitch = 1f;
        if (array.Length == 2 && !OrcSoundCandidates.TryParsePitch(array[1], out pitch))
        {
            return TextCommandResult.Error($"Pitch must be a number from {0.25} to {2.0}.");
        }
        ILoadedSound loadedSound = api.World.LoadSound(new SoundParams
        {
            Location = new AssetLocation(asset),
            Position = new Vec3f(0f, 0f, 0f),
            RelativePosition = true,
            ShouldLoop = false,
            DisposeOnFinish = true,
            SoundType = EnumSoundType.Sound,
            Pitch = pitch,
            Volume = 1f,
            Range = 32f
        });
        if (loadedSound == null)
        {
            return TextCommandResult.Error("Could not load " + asset + "; check the name against .orcsound list.");
        }
        loadedSound.Start();
        return TextCommandResult.Success($"{asset} at pitch {pitch}");
    }
}
