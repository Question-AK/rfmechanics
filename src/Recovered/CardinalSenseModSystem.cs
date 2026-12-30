using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class CardinalSenseModSystem : ModSystem
{
    private const string Channel = "rfmechanics:elf-sense-v1";

    private ICoreServerAPI? sapi;

    private IServerNetworkChannel? server;

    private RFMechanicsConfig serverConfig = new RFMechanicsConfig();

    internal ElfSenseTuning Tuning { get; private set; } = new ElfSenseTuning();

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:elf-sense-v1").RegisterMessageType<ElfSenseTuning>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        api.Network.GetChannel("rfmechanics:elf-sense-v1").SetMessageHandler((ElfSenseTuning tuning) =>
        {
            Tuning = tuning;
        });
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        try
        {
            serverConfig = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Elf cardinal sense using defaults: {0}", ex.Message);
        }
        server = api.Network.GetChannel("rfmechanics:elf-sense-v1");
        api.Event.PlayerNowPlaying += SendTuning;
    }

    private void SendTuning(IServerPlayer player)
    {
        server?.SendPacket(new ElfSenseTuning
        {
            Enabled = serverConfig.EnableElfCardinalSense,
            X = serverConfig.ElfSenseTargetX,
            Z = serverConfig.ElfSenseTargetZ
        }, player);
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.PlayerNowPlaying -= SendTuning;
        }
        base.Dispose();
    }
}
