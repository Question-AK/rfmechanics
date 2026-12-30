using System;
using System.Collections.Generic;
using System.Diagnostics;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using System.Linq;
using Vintagestory.API.Config;

namespace rfmechanics;

public partial class DwarfOreSongModSystem : ModSystem
{
    private ICoreServerAPI? sapi;
    private IServerNetworkChannel? serverChannel;
    private DwarfOreSongIndex? index;
    private RFMechanicsConfig serverConfig = new();
    private readonly List<ListeningSession> listeners = new();
    private readonly Dictionary<string, long> nextRequest = new();
    private readonly Dictionary<string, long> nextListen = new();
    private long serverTickId;
    private int roundRobin;
    private double worstSliceMs;
    private long totalSlices, incompleteAnswers;

    public override void Start(ICoreAPI api)
    {
        base.Start(api);
        api.Network.RegisterChannel("rfmechanics:oresong-v2").RegisterMessageType<OreSongRequest>().RegisterMessageType<OreSongReply>()
            .RegisterMessageType<OreSongChoirPhrase>()
            .RegisterMessageType<OreSongChoirPartner>()
            .RegisterMessageType<OreSongTestSettings>();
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
            api.Logger.Warning("[rfmechanics] Ore-Song using defaults: {0}", ex.Message);
        }
        api.Event.PlayerNowPlaying += (IServerPlayer player) =>
        {
            api.Network.GetChannel("rfmechanics:oresong-v2").SendPacket(OreSongTestSettings.From(serverConfig), player);
        };
        serverChannel = api.Network.GetChannel("rfmechanics:oresong-v2").SetMessageHandler<OreSongRequest>(OnRequest).SetMessageHandler<OreSongChoirPhrase>(OnChoirPhrase);
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, () =>
        {
            index = new DwarfOreSongIndex(api, serverConfig.OreSongCacheChunks, serverConfig.OreSongModdedEquivalents);
            api.Event.ChunkDirty += index.Invalidate;
        });
        api.Event.PlayerDisconnect += OnDisconnect;
        serverTickId = api.Event.RegisterGameTickListener(OnServerTick, 50);
        api.ChatCommands.Create("rforesong").WithDescription("Read Ore-Song server work and cache counters; does not scan or change terrain.").RequiresPrivilege(Privilege.controlserver)
            .HandleWith((TextCommandCallingArgs _) => TextCommandResult.Success($"Ore-Song: {listeners.Count} listeners; {index?.CacheCount ?? 0} cached chunks; {index?.BlocksRead ?? 0} block reads, {index?.PaletteSkips ?? 0} palette skips, {index?.CacheHits ?? 0} cache hits; {totalSlices} work ticks; worst work slice {worstSliceMs:F2}ms (target {BudgetMs:F2}ms); {incompleteAnswers} incomplete answers. Loaded terrain only."));
    }

    private double BudgetMs => double.IsFinite(serverConfig.OreSongServerBudgetMs)
        ? Math.Clamp(serverConfig.OreSongServerBudgetMs, 0.25, 2) : 1;
    private int SettleMs => Math.Clamp(serverConfig.OreSongSettleMs, 1000, 5000);

    private int ListenMaxMs => Math.Clamp(serverConfig.OreSongListenMaxMs, 5000, 60000);

    private int SpacingMs => Math.Clamp(serverConfig.OreSongVoiceSpacingMs, 1000, 10000);
    private int RestMs => Math.Clamp(serverConfig.OreSongRestMs, 1000, 10000);

    private int GatherMs => OreSongChoirRules.GatherMs(serverConfig.OreSongGatherSeconds);

    private double ChoirRange
    {
        get
        {
            if (!double.IsFinite(serverConfig.OreSongChoirRange))
            {
                return 0.0;
            }
            return Math.Max(serverConfig.OreSongChoirRange, 0.0);
        }
    }

    private int MaxPartners => Math.Clamp(serverConfig.OreSongChoirMaxPartners, 0, 7);

    private bool TestBusy
    {
        get
        {
            if (!pending)
            {
                if (answered)
                {
                    return !testPhrase;
                }
                return false;
            }
            return true;
        }
    }

    private void Reply(IServerPlayer player, int id, string state)
    {
        serverChannel?.SendPacket(new OreSongReply
        {
            Id = id,
            State = state,
            ListenMs = ListenMaxMs,
            RestMs = RestMs
        }, player);
    }

    private int PhraseListenMs(int voices)
    {
        return Math.Clamp(OreSongPhraseRules.ListenMs(voices, SpacingMs, 4200, 950), 5000, ListenMaxMs);
    }

    private void OnRequest(IServerPlayer player, OreSongRequest request)
    {
        if (sapi == null)
        {
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        int num = listeners.FindIndex((ListeningSession s) => s.Player.PlayerUID == player.PlayerUID);
        if (request.Cancel)
        {
            if (num >= 0 && listeners[num].Id == request.Id)
            {
                EndSession(num, elapsedMilliseconds, cancelled: true);
            }
        }
        else
        {
            if (nextRequest.TryGetValue(player.PlayerUID, out var value) && elapsedMilliseconds < value)
            {
                return;
            }
            nextRequest[player.PlayerUID] = elapsedMilliseconds + 500;
            if (!serverConfig.DwarfOreSongEnabled)
            {
                Reply(player, request.Id, "disabled");
                return;
            }
            if (index == null || num >= 0 || (nextListen.TryGetValue(player.PlayerUID, out value) && elapsedMilliseconds < value) || listeners.Count >= Math.Clamp(serverConfig.OreSongMaxListeners, 1, 8))
            {
                Reply(player, request.Id, "busy");
                return;
            }
            EntityPlayer entity = player.Entity;
            BlockPos blockPos = new BlockPos(request.X, request.Y, request.Z, entity.Pos.Dimension);
            if (!OreSongRules.IsSeated(entity, server: true) || !RaceTraits.HasTrait(player, serverConfig.DwarfTraitCode) || !OreSongRules.InReach(entity, blockPos, server: true) || !OreSongRules.IsStone(sapi.World.BlockAccessor.GetBlock(blockPos)) || !CanTouchWall(entity, blockPos))
            {
                Reply(player, request.Id, "invalid");
                return;
            }
            int radius = SearchRadius(blockPos);
            ListeningSession listeningSession = new ListeningSession
            {
                Player = player,
                Id = request.Id,
                Wall = blockPos,
                Origin = entity.Pos.XYZ,
                StartedMs = elapsedMilliseconds,
                Query = index.CreateQuery(blockPos, radius, serverConfig.OreSongMaterialWeights, serverConfig.OreSongBandPenalty),
                MaxVoices = OreSongRules.VoicesForChoir(1, serverConfig.OreSongMaxClusters, serverConfig.OreSongChoirVoices)
            };
            if (serverConfig.EnableOreSongChoir)
            {
                listeningSession.Choir = ChoirFor(listeningSession, elapsedMilliseconds);
            }
            listeningSession.Choir?.Members.Add(listeningSession);
            listeners.Add(listeningSession);
            Reply(player, request.Id, "settling");
        }
    }

    private IEnumerable<Choir> OpenChoirs()
    {
        return (from c in listeners.Select((ListeningSession s) => s.Choir).OfType<Choir>()
            where !c.Answered
            select c).Distinct();
    }

    private Choir? ChoirFor(ListeningSession session, long now)
    {
        int dimension = session.Wall.dimension;
        Choir choir = null;
        double num = double.PositiveInfinity;
        foreach (Choir item in OpenChoirs())
        {
            if (item.Dimension == dimension)
            {
                double num2 = item.Center.SquareDistanceTo(session.Origin);
                if (num2 < num && OreSongChoirRules.CanJoin(now - item.OpenedMs, GatherMs, num2, ChoirRange, inSession: false, item.Answered))
                {
                    choir = item;
                    num = num2;
                }
            }
        }
        int joinableOthers = ((choir == null) ? JoinableDwarves(session.Origin, dimension, session.Player) : 0);
        return OreSongChoirRules.Start(choir != null, GatherMs, joinableOthers) switch
        {
            OreSongKnockStart.JoinChoir => choir, 
            OreSongKnockStart.OpenChoir => new Choir
            {
                Center = session.Origin,
                Dimension = dimension,
                OpenedMs = now
            }, 
            _ => null, 
        };
    }

    private int JoinableDwarves(Vec3d center, int dimension, IPlayer? except)
    {
        if (sapi == null)
        {
            return 0;
        }
        int num = 0;
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer other in allOnlinePlayers)
        {
            EntityPlayer entity = other.Entity;
            if (entity != null && !(other.PlayerUID == except?.PlayerUID))
            {
                bool inSession = listeners.Exists((ListeningSession s) => s.Player.PlayerUID == other.PlayerUID);
                if (OreSongChoirRules.Joinable(entity.Alive, entity.Pos.Dimension == dimension, RaceTraits.HasTrait(other, serverConfig.DwarfTraitCode), inSession, entity.Pos.XYZ.SquareDistanceTo(center), ChoirRange))
                {
                    num++;
                }
            }
        }
        return num;
    }

    private int SearchRadius(BlockPos wall)
    {
        int num = Math.Clamp(serverConfig.OreSongListeningRadius, 16, 96);
        if (!serverConfig.EnableOreSongDepthRange || sapi == null)
        {
            return num;
        }
        return (int)Math.Round(OreSongRules.RadiusForDepth(sapi.World.BlockAccessor.GetRainMapHeightAt(wall.X, wall.Z) - wall.Y, serverConfig.OreSongRadiusMid, serverConfig.OreSongDepthMid, serverConfig.OreSongRadiusDeep, serverConfig.OreSongDepthDeep, num));
    }

    private bool CanTouchWall(EntityPlayer entity, BlockPos wall)
    {
        if (sapi == null) return false;
        var from = new Vec3d(entity.Pos.X, entity.Pos.InternalY + entity.LocalEyePos.Y, entity.Pos.Z);
        var to = new Vec3d(wall.X + 0.5, wall.InternalY + 0.5, wall.Z + 0.5);
        BlockSelection? selected = null;
        EntitySelection? selectedEntity = null;
        sapi.World.RayTraceForSelection(from, to, ref selected, ref selectedEntity);
        return selected?.Position.Equals(wall) == true;
    }

    private bool StillListening(ListeningSession session)
    {
        EntityPlayer entity = session.Player.Entity;
        return sapi != null && entity.Pos.Dimension == session.Wall.dimension
            && OreSongRules.IsSeated(entity, true) && entity.Pos.XYZ.SquareDistanceTo(session.Origin) <= OreSongRules.MoveToleranceSq
            && RaceTraits.HasTrait(session.Player, serverConfig.DwarfTraitCode)
            && OreSongRules.IsStone(sapi.World.BlockAccessor.GetBlock(session.Wall));
    }

    private void OnServerTick(float dt)
    {
        if (sapi == null || index == null || listeners.Count == 0)
        {
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        for (int num = listeners.Count - 1; num >= 0; num--)
        {
            ListeningSession listeningSession = listeners[num];
            if (!serverConfig.DwarfOreSongEnabled || !StillListening(listeningSession))
            {
                EndSession(num, elapsedMilliseconds, cancelled: true);
            }
            else if (listeningSession.AnsweredMs > 0 && elapsedMilliseconds - listeningSession.AnsweredMs >= listeningSession.ListenMs)
            {
                EndSession(num, elapsedMilliseconds, cancelled: false);
            }
        }
        if (listeners.Count == 0)
        {
            return;
        }
        Stopwatch stopwatch = Stopwatch.StartNew();
        int num2 = 0;
        int num3 = 0;
        int num4 = 0;
        try
        {
            while (stopwatch.Elapsed.TotalMilliseconds < BudgetMs && num2 < 8 && num3 < 128 && num4 < listeners.Count)
            {
                roundRobin %= listeners.Count;
                ListeningSession listeningSession2 = listeners[roundRobin++];
                if (listeningSession2.AnsweredMs > 0 || listeningSession2.Query.Done)
                {
                    num4++;
                    continue;
                }
                num4 = 0;
                if (index.Step(listeningSession2.Query, elapsedMilliseconds))
                {
                    num2++;
                }
                num3++;
            }
        }
        catch (Exception ex)
        {
            sapi.Logger.Error("[rfmechanics] Ore-Song search cancelled: {0}", ex);
            index.Clear();
            for (int num5 = listeners.Count - 1; num5 >= 0; num5--)
            {
                EndSession(num5, elapsedMilliseconds, cancelled: true);
            }
        }
        stopwatch.Stop();
        if (num3 > 0)
        {
            totalSlices++;
            worstSliceMs = Math.Max(worstSliceMs, stopwatch.Elapsed.TotalMilliseconds);
        }
        foreach (Choir item in OpenChoirs().ToList())
        {
            if (!OreSongChoirRules.ChoirAnswers(elapsedMilliseconds - item.OpenedMs, GatherMs, SettleMs, JoinableDwarves(item.Center, item.Dimension, null), item.Members.All((ListeningSession m) => m.Query.Done), 12000))
            {
                continue;
            }
            item.Answered = true;
            int maxVoices = OreSongRules.VoicesForChoir(item.Members.Count, serverConfig.OreSongMaxClusters, serverConfig.OreSongChoirVoices);
            bool harmony = serverConfig.EnableOreSongChoirHarmony && item.Members.Count >= 2;
            foreach (ListeningSession member in item.Members)
            {
                Answer(member, elapsedMilliseconds, maxVoices, harmony);
            }
        }
        foreach (ListeningSession listener in listeners)
        {
            if (listener.Choir == null && listener.AnsweredMs == 0L && OreSongChoirRules.SoloAnswers(elapsedMilliseconds - listener.StartedMs, SettleMs, listener.Query.Done, 12000))
            {
                Answer(listener, elapsedMilliseconds, listener.MaxVoices, harmony: false);
            }
        }
    }

    private void Answer(ListeningSession session, long now, int maxVoices, bool harmony)
    {
        if (sapi != null)
        {
            OreSongVoice[] array = session.Query.Voices();
            bool flag = !session.Query.Done || session.Query.Incomplete;
            if (flag)
            {
                incompleteAnswers++;
            }
            session.AnsweredMs = now;
            session.MaxVoices = maxVoices;
            session.ListenMs = PhraseListenMs(Math.Min(maxVoices, array.Length));
            session.AnswerVoices = array;
            serverChannel?.SendPacket(new OreSongReply
            {
                Id = session.Id,
                State = "answer",
                Incomplete = flag,
                ListenMs = session.ListenMs,
                RestMs = RestMs,
                Voices = array,
                MaxVoices = maxVoices,
                SpacingMs = SpacingMs,
                MaterialCount = array.Select((OreSongVoice v) => v.Material).Distinct(StringComparer.Ordinal).Count(),
                Harmony = harmony
            }, session.Player);
            sapi.World.PlaySoundAt(new AssetLocation("rfmechanics", "sounds/oresong/knock.ogg"), (double)session.Wall.X + 0.5, (double)session.Wall.InternalY + 0.5, (double)session.Wall.Z + 0.5, session.Player, randomizePitch: false, 12f, 0.65f);
        }
    }

    private void OnChoirPhrase(IServerPlayer player, OreSongChoirPhrase phrase)
    {
        if (!serverConfig.EnableOreSongChoirHarmony || phrase.Voices == null)
        {
            return;
        }
        ListeningSession listeningSession = listeners.Find((ListeningSession s) => s.Player.PlayerUID == player.PlayerUID && s.Id == phrase.Id);
        if (listeningSession?.Choir == null || listeningSession.Choir.Members.Count < 2 || listeningSession.AnsweredMs <= 0 || listeningSession.PhraseRelayed)
        {
            return;
        }
        listeningSession.PhraseRelayed = true;
        OreSongHarmonyVoice[] array = phrase.Voices.Where((OreSongHarmonyVoice v) => v != null).ToArray();
        int[] array2 = OreSongChoirRules.RelayedVoices(array.Select((OreSongHarmonyVoice v) => v.Asset ?? "").ToArray(), listeningSession.AnswerVoices.Select((OreSongVoice v) => v.Asset).ToArray(), listeningSession.MaxVoices, out int[] sentIndex);
        if (array2.Length == 0)
        {
            return;
        }
        OreSongHarmonyVoice[] array3 = new OreSongHarmonyVoice[array2.Length];
        for (int num = 0; num < array2.Length; num++)
        {
            OreSongVoice oreSongVoice = listeningSession.AnswerVoices[array2[num]];
            array3[num] = new OreSongHarmonyVoice
            {
                Asset = oreSongVoice.Asset,
                Grade = oreSongVoice.Grade,
                Semitone = OreSongPhraseRules.SnapSemitone(array[sentIndex[num]].Semitone),
                StartMs = OreSongPhraseRules.VoiceStartMs(num, SpacingMs)
            };
        }
        foreach (ListeningSession member in listeningSession.Choir.Members)
        {
            if (member != listeningSession && StillListening(member) && PartnersOf(member).Contains(listeningSession))
            {
                serverChannel?.SendPacket(new OreSongChoirPartner
                {
                    Id = member.Id,
                    Voices = array3
                }, member.Player);
            }
        }
    }

    private IEnumerable<ListeningSession> PartnersOf(ListeningSession receiver)
    {
        ListeningSession[] others = receiver.Choir.Members.Where((ListeningSession m) => m != receiver).ToArray();
        return from i in OreSongChoirRules.NearestPartners(((IEnumerable<ListeningSession>)others).Select((System.Func<ListeningSession, double>)((ListeningSession m) => m.Origin.SquareDistanceTo(receiver.Origin))).ToArray(), MaxPartners)
            select others[i];
    }

    private void EndSession(int position, long now, bool cancelled)
    {
        ListeningSession listeningSession = listeners[position];
        nextListen[listeningSession.Player.PlayerUID] = now + RestMs;
        if (cancelled)
        {
            Reply(listeningSession.Player, listeningSession.Id, "cancelled");
        }
        listeningSession.Choir?.Members.Remove(listeningSession);
        listeners.RemoveAt(position);
    }

    private void OnDisconnect(IServerPlayer player)
    {
        for (int num = listeners.Count - 1; num >= 0; num--)
        {
            if (!(listeners[num].Player.PlayerUID != player.PlayerUID))
            {
                listeners[num].Choir?.Members.Remove(listeners[num]);
                listeners.RemoveAt(num);
            }
        }
        nextRequest.Remove(player.PlayerUID);
        nextListen.Remove(player.PlayerUID);
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(serverTickId);
            sapi.Event.PlayerDisconnect -= OnDisconnect;
            if (index != null) sapi.Event.ChunkDirty -= index.Invalidate;
        }
        index?.Clear();
        listeners.Clear();
        nextRequest.Clear();
        nextListen.Clear();
        DisposeClient();
        base.Dispose();
    }

    private void RegisterTestCommand(ICoreClientAPI api)
    {
        api.ChatCommands.Create("oresongtest").WithDescription("Ore-Song tuning: .oresongtest <code> [semitones] | phrase [closed] <code> ... | end open|closed | list | reload").IgnoreAdditionalArgs()
            .HandleWith(TestVoiceCommand)
            .BeginSubCommand("list")
            .WithDescription("Print every material code with its note, and the bed and end-cue settings.")
            .HandleWith((TextCommandCallingArgs _) => (!testCommandEnabled) ? OffReply() : TextCommandResult.Success(TestListText()))
            .EndSubCommand()
            .BeginSubCommand("phrase")
            .WithDescription("Play a test phrase of up to OreSongChoirVoices codes; start with closed for the closed end cue.")
            .IgnoreAdditionalArgs()
            .HandleWith(TestPhraseCommand)
            .EndSubCommand()
            .BeginSubCommand("end")
            .WithDescription("Play the open or closed end cue alone.")
            .IgnoreAdditionalArgs()
            .HandleWith(TestEndCommand)
            .EndSubCommand()
            .BeginSubCommand("reload")
            .WithDescription("Re-read the client Ore-Song keys from ModConfig/rfmechanics.json.")
            .HandleWith(TestReloadCommand)
            .EndSubCommand();
    }

    private static TextCommandResult OffReply()
    {
        return TextCommandResult.Success("The Ore-Song test command is off on this server.");
    }

    private static TextCommandResult TestBusyReply()
    {
        return TextCommandResult.Error(Lang.Get("rfmechanics:oresong-busy"));
    }

    private HashSet<string> TestCodes()
    {
        return new HashSet<string>(OreSongTestRules.Codes(materialSemitones));
    }

    private string[] TestListLines()
    {
        return OreSongTestRules.ListLines(materialSemitones);
    }

    private string TestListText()
    {
        return string.Join("\n", TestListLines()) + "\n" + OreSongTestRules.SettingsLine(bedSemitones, bedVolume, endOpenSemitones, endClosedSemitones, spacingMs);
    }

    private void ResetTest()
    {
        if (testPhrase)
        {
            pending = (answered = (testPhrase = false));
            voices = (phraseVoices = Array.Empty<OreSongVoice>());
        }
        StopSounds();
        wallSoundAt = null;
        listenEye = null;
    }

    private static OreSongVoice TestVoiceFor(string code)
    {
        return new OreSongVoice
        {
            Material = code,
            Asset = code,
            DistanceBand = 1,
            Grade = 1f,
            Fullness = 0.5f,
            Bearing = 0,
            Elevation = 0
        };
    }

    private TextCommandResult TestVoiceCommand(TextCommandCallingArgs args)
    {
        if (!testCommandEnabled)
        {
            return OffReply();
        }
        string[] array = OreSongTestRules.Tokens(args.RawArgs.PopAll());
        if (array.Length == 0)
        {
            return TextCommandResult.Success("Usage: .oresongtest <code> [semitones] | phrase [closed] <code> ... | end open|closed | list | reload");
        }
        if (capi == null)
        {
            return TextCommandResult.Error("Not in a world.");
        }
        if (TestBusy)
        {
            return TestBusyReply();
        }
        OreSongTestRequest oreSongTestRequest = OreSongTestRules.ParseVoice(array, TestCodes(), TestListLines());
        if (!oreSongTestRequest.Valid)
        {
            return TextCommandResult.Error(oreSongTestRequest.Error);
        }
        string text = oreSongTestRequest.Codes[0];
        int? semitones = oreSongTestRequest.Semitones;
        int num;
        if (semitones.HasValue)
        {
            int valueOrDefault = semitones.GetValueOrDefault();
            num = OreSongPhraseRules.SnapSemitone(valueOrDefault);
        }
        else
        {
            num = SemitoneFor(text);
        }
        int value = num;
        ResetTest();
        PlayVoice(TestVoiceFor(text), value);
        return TextCommandResult.Success($"{text} at {value} semitones");
    }

    private TextCommandResult TestPhraseCommand(TextCommandCallingArgs args)
    {
        if (!testCommandEnabled)
        {
            return OffReply();
        }
        string[] tokens = OreSongTestRules.Tokens(args.RawArgs.PopAll());
        if (capi == null)
        {
            return TextCommandResult.Error("Not in a world.");
        }
        if (TestBusy)
        {
            return TestBusyReply();
        }
        OreSongTestRequest oreSongTestRequest = OreSongTestRules.ParsePhrase(tokens, TestCodes(), TestListLines(), testMaxVoices);
        if (!oreSongTestRequest.Valid)
        {
            return TextCommandResult.Error(oreSongTestRequest.Error);
        }
        ResetTest();
        OreSongVoice[] array = new OreSongVoice[oreSongTestRequest.Codes.Length];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = TestVoiceFor(oreSongTestRequest.Codes[i]);
        }
        voices = array;
        phraseCount = array.Length;
        phraseVoices = OrderedByNote(array);
        playedVoices = 0;
        endOpen = !oreSongTestRequest.Closed;
        endPlayed = false;
        listenMs = Math.Clamp(OreSongPhraseRules.ListenMs(phraseCount, spacingMs, 4200, 950), 5000, 60000);
        endCueAtMs = Math.Min(OreSongPhraseRules.EndCueStartMs(phraseCount, spacingMs, 4200), listenMs - 950);
        testPhrase = true;
        answered = true;
        answerMs = capi.World.ElapsedMilliseconds;
        StartKnockAndBed();
        return TextCommandResult.Success($"Phrase of {phraseCount}, {(endOpen ? "open" : "closed")} end cue, {listenMs} ms.");
    }

    private TextCommandResult TestEndCommand(TextCommandCallingArgs args)
    {
        if (!testCommandEnabled)
        {
            return OffReply();
        }
        if (!OreSongTestRules.TryParseEnd(OreSongTestRules.Tokens(args.RawArgs.PopAll()), out var closed))
        {
            return TextCommandResult.Error("Usage: .oresongtest end open|closed");
        }
        if (capi == null)
        {
            return TextCommandResult.Error("Not in a world.");
        }
        if (TestBusy)
        {
            return TestBusyReply();
        }
        ResetTest();
        PlayEndCue(!closed);
        return TextCommandResult.Success($"End cue {(closed ? "closed" : "open")} at {(closed ? endClosedSemitones : endOpenSemitones)} semitones");
    }

    private TextCommandResult TestReloadCommand(TextCommandCallingArgs args)
    {
        if (!testCommandEnabled)
        {
            return OffReply();
        }
        if (TestBusy)
        {
            return TestBusyReply();
        }
        if (!LoadClientConfig())
        {
            return TextCommandResult.Error("Could not read ModConfig/rfmechanics.json; the client keys may be unchanged.");
        }
        return TextCommandResult.Success(OreSongTestRules.ReloadReply(OreSongTestRules.Codes(materialSemitones).Length - 1));
    }

    private sealed class ListeningSession
    {
        internal IServerPlayer Player = null!;
        internal int Id;
        internal BlockPos Wall = null!;
        internal Vec3d Origin = null!;
        internal long StartedMs, AnsweredMs;

        internal int MaxVoices;

        internal int ListenMs;
        internal DwarfOreSongIndex.Query Query = null!;

        internal Choir? Choir;

        internal bool PhraseRelayed;

        internal OreSongVoice[] AnswerVoices = Array.Empty<OreSongVoice>();
    }

    private sealed class Choir
    {
        internal Vec3d Center;

        internal int Dimension;

        internal long OpenedMs;

        internal bool Answered;

        internal readonly List<ListeningSession> Members = new List<ListeningSession>();
    }
}
