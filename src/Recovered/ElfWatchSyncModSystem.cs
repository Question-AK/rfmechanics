using System;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfWatchSyncModSystem : ModSystem
{
    private const string Channel = "rfmechanics:elf-watch-v1";

    internal static readonly string[] Keys = new string[73]
    {
        "EnableElfWatchfulness", "WatchfulnessRadius", "WatchfulnessCooldownMinimumSeconds", "WatchfulnessCooldownMaximumSeconds", "WatchfulnessMinimumSpeed", "WatchfulnessObservationSeconds", "WatchfulnessGlimpseCap", "ElfGlimpseBaseLife", "ElfSenseHideRadius", "EnableElfSeasonFeel",
        "EnableElfPatience", "ElfPatienceSeconds", "ElfPatienceMaxRadius", "ElfPatienceMaxGlimpses", "ElfPatienceGlimpseLifeMult", "ElfPatienceObservationSeconds", "EnableElfPatienceWhileMoving", "ElfPatienceSittingSeconds", "EnableElfMoon", "ElfMoonFullBrightness",
        "ElfMoonFullGlimpseLife", "EnableElfForesight", "ElfForesightRainHours", "ElfForesightStormDays", "EnableElfAmbientWisps", "ElfAmbientWispIntervalMin", "ElfAmbientWispIntervalMax", "ElfAmbientWispMax", "ElfAmbientWispMinRange", "ElfAmbientWispMaxRange",
        "ElfWatchDebugCommands", "ElfWispBaseCount", "ElfWispSeasonCountSpring", "ElfWispSeasonCountSummer", "ElfWispSeasonCountAutumn", "ElfWispSeasonCountWinter", "ElfWispPatienceCountMax", "ElfWispMoonCountMax", "ElfWispDayCountFactor", "ElfWispMaxCountSpring",
        "ElfWispMaxCountSummer", "ElfWispMaxCountAutumn", "ElfWispMaxCountWinter", "ElfWispLightCountSpring", "ElfWispLightCountSummer", "ElfWispLightCountAutumn", "ElfWispLightCountWinter", "ElfWispLightChanceSpring", "ElfWispLightChanceSummer", "ElfWispLightChanceAutumn",
        "ElfWispLightChanceWinter", "ElfWispLightRadiusMinSpring", "ElfWispLightRadiusMaxSpring", "ElfWispLightRadiusMinSummer", "ElfWispLightRadiusMaxSummer", "ElfWispLightRadiusMinAutumn", "ElfWispLightRadiusMaxAutumn", "ElfWispLightRadiusMinWinter", "ElfWispLightRadiusMaxWinter", "ElfWispFollowLag",
        "ElfWispRainForesight", "ElfWispRainForesightHours", "ElfWispSeekerRange", "ElfWispSeekerMax", "ElfWispLanternChanceSpring", "ElfWispLanternChanceSummer", "ElfWispLanternChanceAutumn", "ElfWispLanternChanceWinter", "ElfWispLanternLightRadiusSpring", "ElfWispLanternLightRadiusSummer",
        "ElfWispLanternLightRadiusAutumn", "ElfWispLanternLightRadiusWinter", "EnableElfCalm"
    };

    private static readonly PropertyInfo[] Properties = Array.ConvertAll(Keys, (string key) => typeof(RFMechanicsConfig).GetProperty(key) ?? throw new InvalidOperationException("No RFMechanicsConfig key " + key));

    private ICoreServerAPI? sapi;

    private IServerNetworkChannel? server;

    private RFMechanicsConfig serverConfig = new RFMechanicsConfig();

    private ElfWatchTuning? received;

    private RFMechanicsConfig? settings;

    internal RFMechanicsConfig Settings
    {
        get
        {
            RFMechanicsConfig rFMechanicsConfig;
            if (sapi == null)
            {
                rFMechanicsConfig = settings;
                if (rFMechanicsConfig == null)
                {
                    return Build();
                }
            }
            else
            {
                rFMechanicsConfig = serverConfig;
            }
            return rFMechanicsConfig;
        }
    }

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:elf-watch-v1").RegisterMessageType<ElfWatchTuning>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        api.Network.GetChannel("rfmechanics:elf-watch-v1").SetMessageHandler((ElfWatchTuning tuning) =>
        {
            received = tuning;
            settings = null;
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
            api.Logger.Warning("[rfmechanics] Elf watch sync using defaults: {0}", ex.Message);
        }
        server = api.Network.GetChannel("rfmechanics:elf-watch-v1");
        api.Event.PlayerNowPlaying += Send;
    }

    private void Send(IServerPlayer player)
    {
        server?.SendPacket(Snapshot(serverConfig), player);
    }

    private RFMechanicsConfig Build()
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        RFMechanicsConfig rFMechanicsConfig = config?.Clone() ?? new RFMechanicsConfig();
        Apply(received ?? Snapshot(new RFMechanicsConfig()), rFMechanicsConfig);
        if (config != null)
        {
            settings = rFMechanicsConfig;
        }
        return rFMechanicsConfig;
    }

    internal static ElfWatchTuning Snapshot(RFMechanicsConfig from)
    {
        ElfWatchTuning elfWatchTuning = new ElfWatchTuning();
        PropertyInfo[] properties = Properties;
        foreach (PropertyInfo propertyInfo in properties)
        {
            object value = propertyInfo.GetValue(from);
            elfWatchTuning.Values[propertyInfo.Name] = ((value is bool flag) ? ((double)(flag ? 1 : 0)) : Convert.ToDouble(value));
        }
        return elfWatchTuning;
    }

    internal static void Apply(ElfWatchTuning tuning, RFMechanicsConfig to)
    {
        RFMechanicsConfig obj = new RFMechanicsConfig();
        PropertyInfo[] properties = Properties;
        foreach (PropertyInfo propertyInfo in properties)
        {
            if (!tuning.Values.TryGetValue(propertyInfo.Name, out var value))
            {
                propertyInfo.SetValue(to, propertyInfo.GetValue(obj));
            }
            else if (propertyInfo.PropertyType == typeof(bool))
            {
                propertyInfo.SetValue(to, value != 0.0);
            }
            else if (propertyInfo.PropertyType == typeof(int))
            {
                propertyInfo.SetValue(to, (int)Math.Round(value));
            }
            else
            {
                propertyInfo.SetValue(to, value);
            }
        }
    }

    internal static ElfWispSettings WispSettings(RFMechanicsConfig c)
    {
        return new ElfWispSettings
        {
            BaseCount = c.ElfWispBaseCount,
            SpringMax = c.ElfWispMaxCountSpring,
            SummerMax = c.ElfWispMaxCountSummer,
            AutumnMax = c.ElfWispMaxCountAutumn,
            WinterMax = c.ElfWispMaxCountWinter,
            SpringCount = c.ElfWispSeasonCountSpring,
            SummerCount = c.ElfWispSeasonCountSummer,
            AutumnCount = c.ElfWispSeasonCountAutumn,
            WinterCount = c.ElfWispSeasonCountWinter,
            PatienceCountMax = c.ElfWispPatienceCountMax,
            MoonCountMax = c.ElfWispMoonCountMax,
            DayCountFactor = c.ElfWispDayCountFactor,
            SpringLightChance = c.ElfWispLightChanceSpring,
            SummerLightChance = c.ElfWispLightChanceSummer,
            AutumnLightChance = c.ElfWispLightChanceAutumn,
            WinterLightChance = c.ElfWispLightChanceWinter,
            SpringLightRadiusMin = c.ElfWispLightRadiusMinSpring,
            SpringLightRadiusMax = c.ElfWispLightRadiusMaxSpring,
            SummerLightRadiusMin = c.ElfWispLightRadiusMinSummer,
            SummerLightRadiusMax = c.ElfWispLightRadiusMaxSummer,
            AutumnLightRadiusMin = c.ElfWispLightRadiusMinAutumn,
            AutumnLightRadiusMax = c.ElfWispLightRadiusMaxAutumn,
            WinterLightRadiusMin = c.ElfWispLightRadiusMinWinter,
            WinterLightRadiusMax = c.ElfWispLightRadiusMaxWinter,
            SeekerRange = c.ElfWispSeekerRange,
            SeekerMax = c.ElfWispSeekerMax,
            SpringLanternChance = c.ElfWispLanternChanceSpring,
            SummerLanternChance = c.ElfWispLanternChanceSummer,
            AutumnLanternChance = c.ElfWispLanternChanceAutumn,
            WinterLanternChance = c.ElfWispLanternChanceWinter,
            SpringLanternRadius = c.ElfWispLanternLightRadiusSpring,
            SummerLanternRadius = c.ElfWispLanternLightRadiusSummer,
            AutumnLanternRadius = c.ElfWispLanternLightRadiusAutumn,
            WinterLanternRadius = c.ElfWispLanternLightRadiusWinter
        };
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
