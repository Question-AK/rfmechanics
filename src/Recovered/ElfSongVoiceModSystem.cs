using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfSongVoiceModSystem : ModSystem
{
    private sealed class Singer
    {
        public long EntityId;

        public int Semitones;

        public readonly List<string> Recipients = new List<string>();
    }

    private sealed class Note
    {
        public ILoadedSound Sound;

        public long EndMs;
    }

    private sealed class Voice
    {
        public int Seed;

        public int Semitones;

        public float Volume;

        public double NoteSeconds;

        public string Code = "altoflute";

        public double Pitch = 1.0;

        public int NoteIndex;

        public long NextNoteMs;

        public readonly List<Note> Sounding = new List<Note>();
    }

    private sealed class Flow
    {
        public int Action;

        public BlockPos Log;

        public BlockFacing Face;

        public Vec3d LogCentre;

        public float HoldSeconds;

        public long StartMs;

        public long LastMs;

        public double Carry;
    }

    internal sealed class OwnSongInfo
    {
        internal int Seed;

        internal int Semitones;

        internal float Volume;

        internal double NoteSeconds;

        internal double StartSeconds;

        internal bool Audible;

        internal bool HasSite;

        internal double SiteX;

        internal double SiteY;

        internal double SiteZ;
    }

    private const string Channel = "rfmechanics:elf-song-v1";

    private const float SoundRange = 16f;

    private const int TickMs = 50;

    private const int MaxSemitones = 24;

    private const float MinAudibleVolume = 0.01f;

    private const double NoteSlackSeconds = 0.5;

    private const float StopFadeSeconds = 0.35f;

    private const float NoteStartVolume = 0.01f;

    private const string VoiceTypeKey = "voicetype";

    private const string VoicePitchKey = "voicepitch";

    private const double LogScatter = 0.3;

    private const double HandScatter = 0.1;

    private static readonly int WarmBrown = ColorUtil.ToRgba(255, 120, 85, 50);

    private readonly Dictionary<string, Singer> singers = new Dictionary<string, Singer>();

    private readonly Dictionary<long, Voice> voices = new Dictionary<long, Voice>();

    private readonly Dictionary<long, Flow> flows = new Dictionary<long, Flow>();

    private readonly List<long> stale = new List<long>();

    private readonly List<long> staleFlows = new List<long>();

    private ICoreServerAPI? sapi;

    private ICoreClientAPI? capi;

    private IServerNetworkChannel? server;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private long followTickId;

    private double? ownSongSeconds;

    private OwnSongInfo? ownSong;

    internal double? OwnSongSeconds => ownSongSeconds;

    internal bool OwnSongRefused => ownSongSeconds < 0.0;

    internal OwnSongInfo? OwnSong => ownSong;

    internal void BeginOwnSong()
    {
        ownSongSeconds = null;
    }

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:elf-song-v1").RegisterMessageType<ElfSongVoiceMessage>();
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
            api.Logger.Warning("[rfmechanics] Elf song voice defaults: {0}", ex.Message);
        }
        server = api.Network.GetChannel("rfmechanics:elf-song-v1");
        ElfWoodHarvest.SongStarted += OnSongStarted;
        ElfWoodHarvest.SongStopped += OnSongStopped;
        ElfWoodHarvest.HoldMultiplier = ChoirHoldMultiplier;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Network.GetChannel("rfmechanics:elf-song-v1").SetMessageHandler<ElfSongVoiceMessage>(OnMessage);
        followTickId = api.Event.RegisterGameTickListener(OnTick, 50);
        api.Event.LeaveWorld += StopAll;
    }

    private void OnSongStarted(IServerPlayer player)
    {
        if (sapi == null || server == null)
        {
            return;
        }
        EntityPlayer entity = player.Entity;
        if (entity == null)
        {
            return;
        }
        if (!ElfSongFlowRules.ShouldSend(config.EnableElfSongVoice, config.EnableElfSongFlow))
        {
            singers[player.PlayerUID] = new Singer
            {
                EntityId = entity.EntityId
            };
            return;
        }
        EntityPos pos = entity.Pos;
        int seasonSemitones = ElfSeasonRules.Semitones(ElfSeasons.Effective(config, sapi.World, pos.AsBlockPos), config.ElfSongSpringSemitones, config.ElfSongSummerSemitones, config.ElfSongAutumnSemitones, config.ElfSongWinterSemitones);
        bool inChoir = ElfSongVoiceRules.InChoir(NearestOtherSingerDistance(player), config.ElfSongChoirRange);
        int semitones = Math.Clamp(ElfSongVoiceRules.VoiceSemitones(seasonSemitones, inChoir, config.ElfSongHarmonySemitones), -24, 24);
        Singer singer = new Singer
        {
            EntityId = entity.EntityId,
            Semitones = semitones
        };
        ElfSongVoiceMessage elfSongVoiceMessage = new ElfSongVoiceMessage
        {
            EntityId = singer.EntityId,
            Playing = true,
            Semitones = semitones,
            Volume = (float)Math.Clamp(double.IsFinite(config.ElfSongVolume) ? config.ElfSongVolume : 0.25, 0.0, 1.0),
            Seed = sapi.World.Rand.Next(),
            UsePlayerVoice = config.ElfSongUsePlayerVoice,
            NoteSeconds = (float)ElfSongVoiceRules.ClampNoteSeconds(config.ElfSongNoteSeconds),
            Silent = !config.EnableElfSongVoice
        };
        ElfSongSite elfSongSite = ElfWoodHarvest.SiteOf(player);
        elfSongVoiceMessage.FlowAction = ElfSongFlowRules.FlowAction(config.EnableElfSongFlow, elfSongSite?.Action ?? ElfSongAction.None);
        if (elfSongSite != null && ElfSongFlowRules.IsFlowAction(elfSongVoiceMessage.FlowAction))
        {
            elfSongVoiceMessage.LogX = elfSongSite.Log.X;
            elfSongVoiceMessage.LogY = elfSongSite.Log.Y;
            elfSongVoiceMessage.LogZ = elfSongSite.Log.Z;
            elfSongVoiceMessage.LogFace = elfSongSite.Face;
        }
        if (elfSongSite != null)
        {
            elfSongVoiceMessage.HoldSeconds = (float)ElfWoodHarvest.SongHoldSeconds(RFMechanicsModSystem.Config ?? config, sapi.World, player);
        }
        List<IServerPlayer> list = HearersOf(player);
        foreach (IServerPlayer item in list)
        {
            singer.Recipients.Add(item.PlayerUID);
        }
        singers[player.PlayerUID] = singer;
        if (list.Count > 0)
        {
            server.SendPacket(elfSongVoiceMessage, list.ToArray());
        }
    }

    private void OnSongStopped(IServerPlayer player)
    {
        if (sapi == null || server == null || !singers.Remove(player.PlayerUID, out Singer value))
        {
            return;
        }
        List<IServerPlayer> list = new List<IServerPlayer>();
        foreach (string recipient in value.Recipients)
        {
            if (sapi.World.PlayerByUid(recipient) is IServerPlayer { ConnectionState: EnumClientState.Playing } serverPlayer)
            {
                list.Add(serverPlayer);
            }
        }
        if (list.Count != 0)
        {
            server.SendPacket(new ElfSongVoiceMessage
            {
                EntityId = value.EntityId,
                Playing = false,
                Semitones = value.Semitones,
                Volume = 0f
            }, list.ToArray());
        }
    }

    internal void Falter(IServerPlayer player, ElfSongSite? site = null)
    {
        if (sapi != null && server != null && player.Entity != null && (site != null || config.EnableElfSongVoice))
        {
            ElfSongVoiceMessage elfSongVoiceMessage = new ElfSongVoiceMessage
            {
                EntityId = player.Entity.EntityId,
                Failed = true,
                Volume = (float)Math.Clamp(double.IsFinite(config.ElfSongVolume) ? config.ElfSongVolume : 0.25, 0.0, 1.0),
                UsePlayerVoice = config.ElfSongUsePlayerVoice,
                NoteSeconds = (float)ElfSongVoiceRules.ClampNoteSeconds(config.ElfSongNoteSeconds)
            };
            if (site != null)
            {
                elfSongVoiceMessage.Futile = true;
                elfSongVoiceMessage.Silent = !config.EnableElfSongVoice;
                elfSongVoiceMessage.LogX = site.Log.X;
                elfSongVoiceMessage.LogY = site.Log.Y;
                elfSongVoiceMessage.LogZ = site.Log.Z;
                elfSongVoiceMessage.LogFace = site.Face;
            }
            server.SendPacket(elfSongVoiceMessage, HearersOf(player).ToArray());
        }
    }

    private double ChoirHoldMultiplier(IPlayer player)
    {
        if (sapi == null || !(sapi.World.PlayerByUid(player.PlayerUID) is IServerPlayer { Entity: not null } serverPlayer))
        {
            return 1.0;
        }
        return ElfSongVoiceRules.ChoirHoldFactor(ElfSongVoiceRules.InChoir(NearestOtherSingerDistance(serverPlayer), config.ElfSongChoirRange), config.ElfSongChoirHoldFactor);
    }

    private double NearestOtherSingerDistance(IServerPlayer self)
    {
        double num = -1.0;
        EntityPos pos = self.Entity.Pos;
        foreach (KeyValuePair<string, Singer> singer in singers)
        {
            if (!(singer.Key == self.PlayerUID) && sapi.World.PlayerByUid(singer.Key) is IServerPlayer { ConnectionState: EnumClientState.Playing, Entity: { Alive: not false } entity } && entity.Pos.Dimension == pos.Dimension)
            {
                double num2 = entity.Pos.X - pos.X;
                double num3 = entity.Pos.Y - pos.Y;
                double num4 = entity.Pos.Z - pos.Z;
                double num5 = Math.Sqrt(num2 * num2 + num3 * num3 + num4 * num4);
                if (num < 0.0 || num5 < num)
                {
                    num = num5;
                }
            }
        }
        return num;
    }

    private List<IServerPlayer> HearersOf(IServerPlayer singer)
    {
        List<IServerPlayer> list = new List<IServerPlayer>();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (allOnlinePlayers[i] is IServerPlayer { ConnectionState: EnumClientState.Playing, Entity: not null } serverPlayer && serverPlayer.Entity.Pos.Dimension == singer.Entity.Pos.Dimension)
            {
                list.Add(serverPlayer);
            }
        }
        double[] array = new double[list.Count];
        double[] array2 = new double[list.Count];
        double[] array3 = new double[list.Count];
        for (int j = 0; j < array.Length; j++)
        {
            EntityPos pos = list[j].Entity.Pos;
            array[j] = pos.X;
            array2[j] = pos.Y;
            array3[j] = pos.Z;
        }
        EntityPos pos2 = singer.Entity.Pos;
        List<IServerPlayer> list2 = new List<IServerPlayer>();
        int[] array4 = ElfSongVoiceRules.Hearers(pos2.X, pos2.Y, pos2.Z, array, array2, array3, config.ElfSongHearRange);
        foreach (int index in array4)
        {
            list2.Add(list[index]);
        }
        if (!list2.Contains(singer))
        {
            list2.Add(singer);
        }
        return list2;
    }

    private void OnMessage(ElfSongVoiceMessage message)
    {
        if (capi == null)
        {
            return;
        }
        if (message.EntityId == capi.World.Player?.Entity?.EntityId)
        {
            NoteOwnSong(message);
        }
        FadeOutVoice(message.EntityId);
        flows.Remove(message.EntityId);
        if (message.Failed)
        {
            Falter(message);
            if (message.Futile && message.EntityId == capi.World.Player?.Entity?.EntityId)
            {
                ownSongSeconds = -1.0;
                capi.ModLoader.GetModSystem<ElfSongSignModSystem>()?.Refuse(new BlockPos(message.LogX, message.LogY, message.LogZ), message.LogFace);
            }
            return;
        }
        if (message.Playing && message.HoldSeconds > 0f && message.EntityId == capi.World.Player?.Entity?.EntityId)
        {
            ownSongSeconds = message.HoldSeconds;
        }
        if (!message.Playing)
        {
            return;
        }
        StartFlow(message);
        if (message.Silent)
        {
            return;
        }
        RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
        if (rFMechanicsConfig == null || rFMechanicsConfig.EnableElfSongVoice)
        {
            Entity entityById = capi.World.GetEntityById(message.EntityId);
            if (entityById != null)
            {
                long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
                Voice voice = VoiceFor(message, entityById, elapsedMilliseconds);
                voices[message.EntityId] = voice;
                SingDueNotes(voice, entityById, elapsedMilliseconds);
            }
        }
    }

    private void NoteOwnSong(ElfSongVoiceMessage message)
    {
        if (!message.Playing || message.Failed || message.Futile)
        {
            ownSong = null;
            return;
        }
        bool flag = ElfSongFlowRules.IsFlowAction(message.FlowAction) && ElfSongFlowRules.IsValidFace(message.LogFace);
        double x = 0.0;
        double y = 0.0;
        double z = 0.0;
        if (flag)
        {
            Vec3f normalf = BlockFacing.ALLFACES[message.LogFace].Normalf;
            ElfWispSongRules.LogSite(message.LogX, message.LogY, message.LogZ, normalf.X, normalf.Y, normalf.Z, out x, out y, out z);
        }
        ownSong = new OwnSongInfo
        {
            HasSite = flag,
            SiteX = x,
            SiteY = y,
            SiteZ = z,
            Seed = message.Seed,
            Semitones = Math.Clamp(message.Semitones, -24, 24),
            Volume = (float.IsFinite(message.Volume) ? Math.Clamp(message.Volume, 0f, 1f) : 0f),
            NoteSeconds = ElfSongVoiceRules.ClampNoteSeconds(message.NoteSeconds),
            StartSeconds = (double)capi.World.ElapsedMilliseconds / 1000.0,
            Audible = (!message.Silent && (RFMechanicsModSystem.Config?.EnableElfSongVoice ?? true))
        };
    }

    private void Falter(ElfSongVoiceMessage message)
    {
        if (message.Silent)
        {
            return;
        }
        RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
        if (rFMechanicsConfig == null || rFMechanicsConfig.EnableElfSongVoice)
        {
            Entity entityById = capi.World.GetEntityById(message.EntityId);
            if (entityById != null)
            {
                long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
                Voice voice = VoiceFor(message, entityById, elapsedMilliseconds);
                voice.Volume *= 0.5f;
                SoundNote(voice, entityById, elapsedMilliseconds, -5);
            }
        }
    }

    private Voice VoiceFor(ElfSongVoiceMessage message, Entity entity, long now)
    {
        string voiceType = entity.WatchedAttributes.GetString("voicetype") ?? string.Empty;
        string voicePitch = entity.WatchedAttributes.GetString("voicepitch") ?? string.Empty;
        string text = ElfSongVoiceRules.VoiceCode(message.UsePlayerVoice, voiceType);
        double pitch = ElfSongVoiceRules.VoicePitch(message.UsePlayerVoice, voiceType, voicePitch);
        if (text != "altoflute" && !capi.Assets.Exists(VoiceAsset(text)))
        {
            text = "altoflute";
            pitch = 1.0;
        }
        return new Voice
        {
            Seed = message.Seed,
            Semitones = Math.Clamp(message.Semitones, -24, 24),
            Volume = (float.IsFinite(message.Volume) ? Math.Clamp(message.Volume, 0f, 1f) : 0f),
            NoteSeconds = ElfSongVoiceRules.ClampNoteSeconds(message.NoteSeconds),
            Code = text,
            Pitch = pitch,
            NextNoteMs = now
        };
    }

    private void OnTick(float dt)
    {
        if (capi == null || (voices.Count == 0 && flows.Count == 0))
        {
            return;
        }
        long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
        if (flows.Count > 0)
        {
            TickFlows(elapsedMilliseconds);
        }
        if (voices.Count == 0)
        {
            return;
        }
        stale.Clear();
        foreach (KeyValuePair<long, Voice> voice in voices)
        {
            Entity entityById = capi.World.GetEntityById(voice.Key);
            if (entityById == null || !entityById.Alive)
            {
                stale.Add(voice.Key);
                continue;
            }
            Voice value = voice.Value;
            Vec3f position = EntityPosition(entityById);
            for (int num = value.Sounding.Count - 1; num >= 0; num--)
            {
                Note note = value.Sounding[num];
                if (note.Sound.IsDisposed || note.EndMs < elapsedMilliseconds)
                {
                    value.Sounding.RemoveAt(num);
                }
                else
                {
                    note.Sound.SetPosition(position);
                }
            }
            SingDueNotes(value, entityById, elapsedMilliseconds);
        }
        foreach (long item in stale)
        {
            FadeOutVoice(item);
        }
    }

    private void StartFlow(ElfSongVoiceMessage message)
    {
        if (capi != null && ElfSongFlowRules.IsFlowAction(message.FlowAction) && ElfSongFlowRules.IsValidFace(message.LogFace))
        {
            RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
            if (rFMechanicsConfig == null || rFMechanicsConfig.EnableElfSongFlow)
            {
                BlockFacing blockFacing = BlockFacing.ALLFACES[message.LogFace];
                Vec3f normalf = blockFacing.Normalf;
                long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
                flows[message.EntityId] = new Flow
                {
                    Action = message.FlowAction,
                    Log = new BlockPos(message.LogX, message.LogY, message.LogZ),
                    Face = blockFacing,
                    LogCentre = new Vec3d((double)message.LogX + 0.5 + (double)normalf.X * 0.55, (double)message.LogY + 0.5 + (double)normalf.Y * 0.55, (double)message.LogZ + 0.5 + (double)normalf.Z * 0.55),
                    HoldSeconds = message.HoldSeconds,
                    StartMs = elapsedMilliseconds,
                    LastMs = elapsedMilliseconds
                };
            }
        }
    }

    private void TickFlows(long now)
    {
        staleFlows.Clear();
        foreach (KeyValuePair<long, Flow> flow in flows)
        {
            Flow value = flow.Value;
            Entity entityById = capi.World.GetEntityById(flow.Key);
            double elapsedSeconds = (double)(now - value.StartMs) / 1000.0;
            if (entityById == null || !entityById.Alive || ElfSongFlowRules.Expired(elapsedSeconds, value.HoldSeconds))
            {
                staleFlows.Add(flow.Key);
                continue;
            }
            double carry = ElfSongFlowRules.NextCarry(value.Carry, ElfSongFlowRules.Progress(elapsedSeconds, value.HoldSeconds), (double)(now - value.LastMs) / 1000.0);
            value.LastMs = now;
            value.Carry = ElfSongFlowRules.LeftOver(carry);
            int num = ElfSongFlowRules.WholeParticles(carry);
            if (num != 0)
            {
                Vec3d hands = HandsOf(entityById);
                for (int i = 0; i < num; i++)
                {
                    SpawnFlowParticle(value, hands);
                }
            }
        }
        foreach (long staleFlow in staleFlows)
        {
            flows.Remove(staleFlow);
        }
    }

    private static Vec3d HandsOf(Entity entity)
    {
        double yaw = (entity as EntityAgent)?.BodyYaw ?? entity.Pos.Yaw;
        return new Vec3d(ElfSongFlowRules.HandX(entity.Pos.X, yaw), ElfSongFlowRules.HandY(entity.Pos.Y, entity.Properties.EyeHeight), ElfSongFlowRules.HandZ(entity.Pos.Z, yaw));
    }

    private void SpawnFlowParticle(Flow flow, Vec3d hands)
    {
        Random rand = capi.World.Rand;
        bool flag = flow.Action == 1;
        Vec3d vec3d = Scatter(flag ? flow.LogCentre : hands, flag ? 0.3 : 0.1, rand);
        Vec3d vec3d2 = Scatter(flag ? hands : flow.LogCentre, flag ? 0.1 : 0.3, rand);
        int randomColor = capi.World.BlockAccessor.GetBlock(flow.Log).GetRandomColor(capi, flow.Log, flow.Face);
        randomColor = (((randomColor == 0) ? WarmBrown : randomColor) & 0xFFFFFF) | -1442840576;
        Vec3f vec3f = new Vec3f((float)ElfSongFlowRules.Velocity(vec3d.X, vec3d2.X, 0.9), (float)ElfSongFlowRules.Velocity(vec3d.Y, vec3d2.Y, 0.9), (float)ElfSongFlowRules.Velocity(vec3d.Z, vec3d2.Z, 0.9));
        capi.World.SpawnParticles(new SimpleParticleProperties(1f, 1f, randomColor, vec3d, vec3d, vec3f, vec3f, 0.9f, 0f, 0.15f, 0.3f, EnumParticleModel.Quad)
        {
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.QUADRATIC, -16f),
            WithTerrainCollision = false
        });
    }

    private static Vec3d Scatter(Vec3d centre, double radius, Random rand)
    {
        return centre.AddCopy((rand.NextDouble() * 2.0 - 1.0) * radius, (rand.NextDouble() * 2.0 - 1.0) * radius, (rand.NextDouble() * 2.0 - 1.0) * radius);
    }

    private void SingDueNotes(Voice voice, Entity entity, long now)
    {
        if (now >= voice.NextNoteMs)
        {
            long num = (long)(voice.NoteSeconds * 1000.0);
            PlayNote(voice, entity, now);
            voice.NextNoteMs += num;
            if (voice.NextNoteMs <= now)
            {
                voice.NextNoteMs = now + num;
            }
        }
    }

    private void PlayNote(Voice voice, Entity entity, long now)
    {
        SoundNote(voice, entity, now, ElfSongVoiceRules.NoteSemitones(voice.Seed, voice.NoteIndex++));
    }

    private void SoundNote(Voice voice, Entity entity, long now, int scaleSemitones)
    {
        if (capi == null || voice.Volume < 0.01f)
        {
            return;
        }
        float pitch = (float)ElfSongVoiceRules.NotePitch(voice.Pitch, voice.Semitones, scaleSemitones);
        ILoadedSound loadedSound = LoadNote(voice.Code, pitch, entity);
        if (loadedSound == null && voice.Code != "altoflute")
        {
            voice.Code = "altoflute";
            voice.Pitch = 1.0;
            pitch = (float)ElfSongVoiceRules.NotePitch(1.0, voice.Semitones, scaleSemitones);
            loadedSound = LoadNote(voice.Code, pitch, entity);
        }
        if (loadedSound == null)
        {
            return;
        }
        float num = (float)ElfSongVoiceRules.NoteAttackSeconds(voice.NoteSeconds);
        float fade = (float)ElfSongVoiceRules.NoteFadeSeconds(voice.NoteSeconds);
        loadedSound.Start();
        loadedSound.FadeTo(voice.Volume, num, (ILoadedSound rising) =>
        {
            if (!rising.IsDisposed)
            {
                rising.FadeOutAndStop(fade);
            }
        });
        voice.Sounding.Add(new Note
        {
            Sound = loadedSound,
            EndMs = now + (long)(((double)(num + fade) + 0.5) * 1000.0)
        });
    }

    private ILoadedSound? LoadNote(string code, float pitch, Entity entity)
    {
        return capi.World.LoadSound(new SoundParams
        {
            Location = VoiceAsset(code),
            Position = EntityPosition(entity),
            Pitch = pitch,
            Volume = 0.01f,
            ShouldLoop = false,
            DisposeOnFinish = true,
            Range = 16f
        });
    }

    private static AssetLocation VoiceAsset(string code)
    {
        return new AssetLocation("game", "sounds/voice/" + code);
    }

    private static Vec3f EntityPosition(Entity entity)
    {
        return new Vec3f((float)entity.Pos.X, (float)entity.Pos.Y + 1f, (float)entity.Pos.Z);
    }

    private void FadeOutVoice(long entityId)
    {
        if (!voices.Remove(entityId, out Voice value))
        {
            return;
        }
        foreach (Note item in value.Sounding)
        {
            if (!item.Sound.IsDisposed)
            {
                item.Sound.FadeOutAndStop(0.35f);
            }
        }
    }

    private void StopAll()
    {
        foreach (Voice value in voices.Values)
        {
            foreach (Note item in value.Sounding)
            {
                item.Sound.Stop();
                item.Sound.Dispose();
            }
        }
        voices.Clear();
        flows.Clear();
        ownSong = null;
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            ElfWoodHarvest.SongStarted -= OnSongStarted;
            ElfWoodHarvest.SongStopped -= OnSongStopped;
            ElfWoodHarvest.HoldMultiplier = null;
        }
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(followTickId);
            capi.Event.LeaveWorld -= StopAll;
        }
        StopAll();
        singers.Clear();
        base.Dispose();
    }
}
