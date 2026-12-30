using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class OrcConfigSyncModSystem : ModSystem
{
    private const string Channel = "rfmechanics-orcconfig";

    internal static readonly string[] ExtraKeys = new string[40]
    {
        "RendHoldSeconds", "EnableRend", "RendReach", "SmellEnabled", "SmellFocusFogDensity", "SmellArrivalRadius", "SmellSwayAmplitude", "SmellVisualSizeExponent", "SmellParticleSizeBase", "SmellParticleSizePerSize",
        "SmellParticleSizeMin", "SmellParticleSizeMax", "SmellDriftSpeed", "SmellColorPredator", "SmellColorHerbivore", "SmellColorOmnivore", "SmellColorUnknown", "SmellUseEntityTags", "SmellPredatorTags", "SmellForcePredatorCodes",
        "EnableHaze", "HazeTickIntervalMs", "HazeRenderRange", "HazeOpacity", "HazeParticleSize", "HazeLifeSeconds", "HazeWindAffected", "HazeBurnDensity", "HazeBloodedDensity", "HazeFrenzyDensity",
        "HazeBurnGlow", "HazeFrenzyGlow", "HazeBurnColorRgb", "HazeFrenzyColorRgb", "HazeBloodDripDensity", "HazeBloodDripColorRgb", "HazeBloodDripLifeSeconds", "EnableHeadroomGuard", "HeadroomGuardMinStandingHeight", "HeadroomGuardEyeMargin"
    };

    private static readonly PropertyInfo[] Properties = (from p in typeof(RFMechanicsConfig).GetProperties(BindingFlags.Instance | BindingFlags.Public)
        where (p.Name.Contains("Orc") || ExtraKeys.Contains(p.Name)) && p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0
        select p).ToArray();

    private ICoreAPI? api;

    private ICoreServerAPI? sapi;

    private IServerNetworkChannel? server;

    public override void Start(ICoreAPI api)
    {
        this.api = api;
        api.Network.RegisterChannel("rfmechanics-orcconfig").RegisterMessageType<OrcConfigPacket>();
    }

    public override void StartClientSide(ICoreClientAPI capi)
    {
        capi.Network.GetChannel("rfmechanics-orcconfig").SetMessageHandler((OrcConfigPacket packet) =>
        {
            Apply(packet.Json);
        });
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        server = api.Network.GetChannel("rfmechanics-orcconfig");
        api.Event.PlayerNowPlaying += Send;
    }

    private void Send(IServerPlayer player)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null)
        {
            server?.SendPacket(new OrcConfigPacket
            {
                Json = Serialize(config)
            }, player);
        }
    }

    internal static string Serialize(RFMechanicsConfig config)
    {
        JObject jObject = new JObject();
        PropertyInfo[] properties = Properties;
        foreach (PropertyInfo propertyInfo in properties)
        {
            jObject[propertyInfo.Name] = JToken.FromObject(propertyInfo.GetValue(config));
        }
        return jObject.ToString(Formatting.None);
    }

    private void Apply(string json)
    {
        OrcSmellClassifier.ClearCategoryCache();
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null)
        {
            return;
        }
        try
        {
            JObject jObject = JObject.Parse(json);
            PropertyInfo[] properties = Properties;
            foreach (PropertyInfo propertyInfo in properties)
            {
                if (jObject.TryGetValue(propertyInfo.Name, out JToken value) && value.Type != JTokenType.Null)
                {
                    propertyInfo.SetValue(config, value.ToObject(propertyInfo.PropertyType));
                }
            }
        }
        catch (Exception ex)
        {
            api?.Logger.Warning("[rfmechanics] Orc config sync failed, keeping local values: {0}", ex.Message);
        }
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.PlayerNowPlaying -= Send;
        }
        base.Dispose();
    }
}
