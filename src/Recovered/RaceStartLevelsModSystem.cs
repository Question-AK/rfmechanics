using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace rfmechanics;

public class RaceStartLevelsModSystem : ModSystem
{
    private const string AlmanacModId = "almanactcm";

    private const string AlmanacSystemName = "AlmanacTcm.AlmanacTcmModSystem";

    private const string LogPrefix = "[rfmechanics] B1 Almanac start rank: ";

    private ICoreServerAPI? sapi;

    private object? leveling;

    private object? affinity;

    private bool bound;

    private MethodInfo? syncDomain;

    private MethodInfo? getDomainSet;

    private MethodInfo? resolveBand;

    private FieldInfo? bandStart;

    private PropertyInfo? playerDomains;

    private PropertyInfo? domainOf;

    private PropertyInfo? enabledOf;

    private PropertyInfo? codeOf;

    private PropertyInfo? levelOf;

    private PropertyInfo? hiddenOf;

    private readonly Dictionary<string, (SyncedTreeAttribute attributes, Action reapply)> raceListeners = new Dictionary<string, (SyncedTreeAttribute, Action)>();

    private static readonly string[] RaceNames = (from name in Enum.GetNames(typeof(PlayerRace))
        where name != "None"
        select name).ToArray();

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config != null && !config.EnableRaceStartLevels)
        {
            return;
        }
        if (!api.ModLoader.IsModEnabled("almanactcm"))
        {
            api.Logger.Notification("[rfmechanics] B1 Almanac start rank: almanactcm not loaded, skipped");
            return;
        }
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, Bind);
        api.Event.PlayerDisconnect += (IServerPlayer player) =>
        {
            UnregisterRaceListeners(player.PlayerUID);
        };
        RFMechanicsConfig? config2 = RFMechanicsModSystem.Config;
        if (config2 == null || config2.EnableRaceLevelResetCommand)
        {
            RegisterResetCommand(api);
        }
    }

    private void Bind()
    {
        if (sapi != null)
        {
            object modSystem = sapi.ModLoader.GetModSystem("AlmanacTcm.AlmanacTcmModSystem");
            leveling = modSystem?.GetType().GetProperty("Server")?.GetValue(modSystem);
            EventInfo eventInfo = leveling?.GetType().GetEvent("DomainSetReady");
            syncDomain = leveling?.GetType().GetMethod("SyncDomain");
            getDomainSet = leveling?.GetType().GetMethod("GetDomainSet");
            Type[] array = eventInfo?.EventHandlerType?.GetGenericArguments();
            Type type = ((array != null && array.Length == 2) ? array[1] : null);
            Type[] array2 = type?.GetProperty("PlayerDomains")?.PropertyType.GetGenericArguments();
            Type type2 = ((array2 != null && array2.Length == 1) ? array2[0] : null);
            playerDomains = type?.GetProperty("PlayerDomains");
            domainOf = type2?.GetProperty("Domain");
            levelOf = type2?.GetProperty("Level");
            hiddenOf = type2?.GetProperty("Hidden");
            enabledOf = domainOf?.PropertyType.GetProperty("Enabled");
            codeOf = domainOf?.PropertyType.GetProperty("Code");
            affinity = modSystem?.GetType().GetProperty("Affinity")?.GetValue(modSystem);
            resolveBand = affinity?.GetType().GetMethod("ResolveBand", new Type[2]
            {
                typeof(IPlayer),
                typeof(string)
            });
            bandStart = resolveBand?.ReturnType.GetField("StartLevel");
            MethodInfo method = typeof(RaceStartLevelsModSystem).GetMethod("OnDomainSetReady", BindingFlags.Instance | BindingFlags.NonPublic);
            if (eventInfo?.EventHandlerType == null || method == null || syncDomain == null || playerDomains == null || domainOf == null || enabledOf == null || codeOf == null || hiddenOf == null || levelOf?.GetSetMethod(nonPublic: true) == null)
            {
                sapi.Logger.Warning("[rfmechanics] B1 Almanac start rank: almanactcm members not found (version mismatch), skipped");
                return;
            }
            eventInfo.AddEventHandler(leveling, Delegate.CreateDelegate(eventInfo.EventHandlerType, this, method));
            bound = true;
        }
    }

    private void OnDomainSetReady(IServerPlayer player, object domainSet)
    {
        ApplyStartLevels(player, domainSet);
        SyncedTreeAttribute syncedTreeAttribute = player.Entity?.WatchedAttributes;
        if (syncedTreeAttribute == null)
        {
            return;
        }
        Action action = () =>
        {
            double num = RFMechanicsModSystem.Config?.ElfIdentityTickInterval ?? 2.0;
            sapi?.Event.RegisterCallback((float _) =>
            {
                if (player.ConnectionState == EnumClientState.Playing)
                {
                    ApplyStartLevels(player, domainSet);
                }
            }, (int)(num * 1000.0) + 500);
        };
        UnregisterRaceListeners(player.PlayerUID);
        raceListeners[player.PlayerUID] = (syncedTreeAttribute, action);
        syncedTreeAttribute.RegisterModifiedListener("characterClass", action);
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableRaceChangeRefresh)
        {
            syncedTreeAttribute.RegisterModifiedListener("skinModel", action);
            syncedTreeAttribute.RegisterModifiedListener("extraTraits", action);
        }
    }

    private void UnregisterRaceListeners(string playerUid)
    {
        if (raceListeners.TryGetValue(playerUid, out (SyncedTreeAttribute, Action) value))
        {
            value.Item1.UnregisterListener(value.Item2);
            raceListeners.Remove(playerUid);
        }
    }

    private void ApplyStartLevels(IServerPlayer player, object domainSet)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableRaceStartLevels)
        {
            return;
        }
        PlayerRace valueOrDefault = (player.Entity?.GetBehavior<PlayerRaceBehavior>()?.Race).GetValueOrDefault();
        if (valueOrDefault == PlayerRace.None || !(playerDomains?.GetValue(domainSet) is IEnumerable enumerable))
        {
            return;
        }
        foreach (object item in enumerable)
        {
            object value = domainOf.GetValue(item);
            if (value == null)
            {
                continue;
            }
            object value2 = enabledOf.GetValue(value);
            if (!(value2 is bool) || !(bool)value2)
            {
                continue;
            }
            string text = ((string)codeOf.GetValue(value)) ?? "";
            int? num = RaceStartLevelsRules.StartLevelFor(config.RaceStartLevels, valueOrDefault.ToString(), text);
            if (!num.HasValue)
            {
                continue;
            }
            int num2 = (int)levelOf.GetValue(item);
            if (RaceStartLevelsRules.Resolve(num2, num.Value) > num2)
            {
                levelOf.GetSetMethod(nonPublic: true).Invoke(item, new object[1] { num.Value });
                int num3 = (int)levelOf.GetValue(item);
                if (num3 > num2)
                {
                    hiddenOf.SetValue(item, false);
                    syncDomain.Invoke(leveling, new object[2] { player, item });
                    sapi.Logger.Notification("[rfmechanics] B1 Almanac start rank: {0} {1}: {2} start level {3}", player.PlayerName, text, valueOrDefault, num3);
                }
            }
        }
    }

    private void RegisterResetCommand(ICoreServerAPI api)
    {
        CommandArgumentParsers parsers = api.ChatCommands.Parsers;
        api.ChatCommands.Create("rfresetlevels").WithDescription("rfresetlevels <player> <oldrace> [confirm]: list, or with confirm lower, Almanac levels still at the old race's start level.").RequiresPrivilege(Privilege.controlserver)
            .WithArgs(parsers.OnlinePlayer("player"), parsers.Word("oldrace", RaceNames), parsers.OptionalWord("confirm"))
            .HandleWith(OnResetLevels);
    }

    private TextCommandResult OnResetLevels(TextCommandCallingArgs args)
    {
        if (!(args[0] is IServerPlayer serverPlayer))
        {
            return TextCommandResult.Error(Lang.Get("rfmechanics:rfresetlevels-noplayer"));
        }
        string text = RaceNames.FirstOrDefault((string name) => string.Equals(name, args[1] as string, StringComparison.OrdinalIgnoreCase));
        if (text == null)
        {
            return TextCommandResult.Error(Lang.Get("rfmechanics:rfresetlevels-badrace", args[1], string.Join(", ", RaceNames)));
        }
        string text2 = args[2] as string;
        if (!string.IsNullOrEmpty(text2) && !string.Equals(text2, "confirm", StringComparison.OrdinalIgnoreCase))
        {
            return TextCommandResult.Error(Lang.Get("rfmechanics:rfresetlevels-badconfirm"));
        }
        bool flag = !string.IsNullOrEmpty(text2);
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !bound || getDomainSet == null)
        {
            return TextCommandResult.Error(Lang.Get("rfmechanics:rfresetlevels-noalmanac"));
        }
        object obj = getDomainSet.Invoke(leveling, new object[1] { serverPlayer });
        if (obj == null || !(playerDomains.GetValue(obj) is IEnumerable enumerable))
        {
            return TextCommandResult.Error(Lang.Get("rfmechanics:rfresetlevels-nodomains", serverPlayer.PlayerName));
        }
        bool flag2 = affinity != null && resolveBand != null && bandStart != null;
        if (flag && !flag2)
        {
            return TextCommandResult.Error(Lang.Get("rfmechanics:rfresetlevels-noclass-refused"));
        }
        string text3 = (serverPlayer.Entity?.GetBehavior<PlayerRaceBehavior>()?.Race).GetValueOrDefault().ToString();
        List<(object, string, int, int)> list = new List<(object, string, int, int)>();
        foreach (object item in enumerable)
        {
            object value = domainOf.GetValue(item);
            if (value == null)
            {
                continue;
            }
            object value2 = enabledOf.GetValue(value);
            if (!(value2 is bool) || !(bool)value2)
            {
                continue;
            }
            string text4 = ((string)codeOf.GetValue(value)) ?? "";
            int? num = RaceStartLevelsRules.StartLevelFor(config.RaceStartLevels, text, text4);
            if (num.HasValue)
            {
                int valueOrDefault = RaceStartLevelsRules.StartLevelFor(config.RaceStartLevels, text3, text4).GetValueOrDefault();
                int classStart = (flag2 ? ClassStartLevel(serverPlayer, text4) : 0);
                int num2 = (int)levelOf.GetValue(item);
                int num3 = RaceStartLevelsRules.ResetLevel(num2, num.Value, valueOrDefault, classStart);
                if (num3 < num2)
                {
                    list.Add((item, text4, num2, num3));
                }
            }
        }
        StringBuilder stringBuilder = new StringBuilder();
        if (!flag2)
        {
            stringBuilder.AppendLine(Lang.Get("rfmechanics:rfresetlevels-noclass"));
        }
        if (list.Count == 0)
        {
            stringBuilder.Append(Lang.Get("rfmechanics:rfresetlevels-none", serverPlayer.PlayerName, text, text3));
            return TextCommandResult.Success(stringBuilder.ToString());
        }
        stringBuilder.AppendLine(Lang.Get(flag ? "rfmechanics:rfresetlevels-applied" : "rfmechanics:rfresetlevels-preview", serverPlayer.PlayerName, text, text3));
        MethodInfo setMethod = levelOf.GetSetMethod(nonPublic: true);
        foreach (var item2 in list)
        {
            int num4 = item2.Item4;
            if (flag)
            {
                setMethod.Invoke(item2.Item1, new object[1] { item2.Item4 });
                syncDomain.Invoke(leveling, new object[2] { serverPlayer, item2.Item1 });
                num4 = (int)levelOf.GetValue(item2.Item1);
                sapi.Logger.Notification("[rfmechanics] B1 Almanac start rank: /rfresetlevels {0} {1}: {2} to {3} ({4} to {5})", serverPlayer.PlayerName, item2.Item2, item2.Item3, num4, text, text3);
            }
            stringBuilder.AppendLine(Lang.Get("rfmechanics:rfresetlevels-line", item2.Item2, item2.Item3, num4));
        }
        return TextCommandResult.Success(stringBuilder.ToString().TrimEnd());
    }

    private int ClassStartLevel(IServerPlayer player, string code)
    {
        object obj = resolveBand.Invoke(affinity, new object[2] { player, code });
        if (obj != null)
        {
            return (int)bandStart.GetValue(obj);
        }
        return 0;
    }
}
