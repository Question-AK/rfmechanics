using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using System.Diagnostics;
using System.Linq;
using Vintagestory.API.Server;

namespace rfmechanics;

public partial class DwarfOreSongModSystem
{
    private readonly record struct PartnerVoice(int Partner, OreSongHarmonyVoice Voice);

    private ICoreClientAPI? capi;
    private IClientNetworkChannel? clientChannel;
    private long clientTickId, requestedMs, answerMs, readyMs;
    private int requestId, phrase, playedVoices, listenMs = 10000, restMs = 3000;

    private int phraseCount;

    private int spacingMs = 3500;

    private int endCueAtMs;
    private bool pending, answered, waitingNotice;

    private bool endOpen;

    private bool endPlayed;

    private bool testPhrase;

    private bool testCommandEnabled;
    private BlockPos? clientWall;

    private BlockPos? lastAnsweredWall;
    private Vec3d? clientOrigin;

    private Vec3f? wallSoundAt;
    private OreSongVoice[] voices = Array.Empty<OreSongVoice>();

    private OreSongVoice[] phraseVoices = Array.Empty<OreSongVoice>();
    private int voicesPerPhrase = 3;
    private float playbackVolume = 1;

    private float fadeOutSeconds = 1f;
    private readonly List<ILoadedSound> playing = new();

    private readonly List<ILoadedSound> voiceSounds = new List<ILoadedSound>();

    private ILoadedSound? bed;

    private bool bedStopping;

    private double rotationResetBlocks = 4.0;

    private Dictionary<string, int> materialSemitones = new Dictionary<string, int>();

    private float voiceFadeSeconds = 0.5f;

    private float bedVolume = 0.16f;

    private int bedSemitones;

    private int endOpenSemitones = 7;

    private int endClosedSemitones = -12;

    private int testMaxVoices = 5;

    private bool harmonyEnabled = true;

    private float partnerVolume = 0.5f;

    private int harmonySemitones = 7;

    private readonly List<PartnerVoice> partnerVoices = new List<PartnerVoice>();

    private readonly List<List<ILoadedSound>> partnerSounds = new List<List<ILoadedSound>>();

    private const int PartnerBand = 1;

    private bool worldAnchor = true;

    private float referenceDistance = 3.01f;

    private double[] bandDistances = new double[4] { 3.0, 6.0, 12.0, 20.0 };

    private Vec3d? listenEye;

    private const float LegacyFalloffStart = 8f;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        clientChannel = api.Network.GetChannel("rfmechanics:oresong-v2").SetMessageHandler<OreSongReply>(OnReply).SetMessageHandler<OreSongChoirPartner>(OnPartner)
            .SetMessageHandler((OreSongTestSettings s) =>
            {
                testCommandEnabled = s.EnableTestCommand;
            });
        api.Event.LeaveWorld += () =>
        {
            testCommandEnabled = false;
        };
        LoadClientConfig();
        RegisterTestCommand(api);
        clientTickId = api.Event.RegisterGameTickListener(OnClientTick, 50);
    }

    private bool LoadClientConfig()
    {
        if (capi == null)
        {
            return false;
        }
        try
        {
            RFMechanicsConfig rFMechanicsConfig = capi.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
            playbackVolume = (float.IsFinite(rFMechanicsConfig.OreSongVolume) ? Math.Clamp(rFMechanicsConfig.OreSongVolume, 0f, 2f) : 1f);
            rotationResetBlocks = Math.Max(rFMechanicsConfig.OreSongRotationResetBlocks, 0);
            materialSemitones = rFMechanicsConfig.OreSongMaterialSemitones ?? new Dictionary<string, int>();
            voiceFadeSeconds = (float)Math.Clamp(rFMechanicsConfig.OreSongVoiceFadeMs, 0, 3000) / 1000f;
            bedSemitones = Math.Clamp(rFMechanicsConfig.OreSongBedSemitones, -24, 24);
            bedVolume = (double.IsFinite(rFMechanicsConfig.OreSongBedVolume) ? ((float)Math.Clamp(rFMechanicsConfig.OreSongBedVolume, 0.0, 1.0)) : 0.16f);
            endOpenSemitones = Math.Clamp(rFMechanicsConfig.OreSongEndOpenSemitones, -24, 24);
            endClosedSemitones = Math.Clamp(rFMechanicsConfig.OreSongEndClosedSemitones, -24, 24);
            fadeOutSeconds = (float.IsFinite(rFMechanicsConfig.OreSongFadeOutSeconds) ? Math.Clamp(rFMechanicsConfig.OreSongFadeOutSeconds, 0.1f, 3f) : 1f);
            worldAnchor = rFMechanicsConfig.EnableOreSongWorldAnchor;
            referenceDistance = (double.IsFinite(rFMechanicsConfig.OreSongReferenceDistance) ? ((float)Math.Clamp(rFMechanicsConfig.OreSongReferenceDistance, 0.5, 32.0)) : 3.01f);
            double[] oreSongBandDistances = rFMechanicsConfig.OreSongBandDistances;
            if (oreSongBandDistances != null && oreSongBandDistances.Length > 0)
            {
                bandDistances = oreSongBandDistances;
            }
            testMaxVoices = Math.Clamp(rFMechanicsConfig.OreSongChoirVoices, 1, 5);
            harmonyEnabled = rFMechanicsConfig.EnableOreSongChoirHarmony;
            partnerVolume = (double.IsFinite(rFMechanicsConfig.OreSongChoirPartnerVolume) ? ((float)Math.Clamp(rFMechanicsConfig.OreSongChoirPartnerVolume, 0.0, 1.0)) : 0.5f);
            harmonySemitones = Math.Clamp(rFMechanicsConfig.OreSongChoirHarmonySemitones, -24, 24);
            return true;
        }
        catch
        {
            return false;
        }
    }

    internal bool TryTrigger(ICoreClientAPI api)
    {
        if (clientChannel == null || !clientChannel.Connected)
        {
            Hint("unavailable");
            return true;
        }
        EntityPlayer entityPlayer = api.World.Player?.Entity;
        if (entityPlayer == null)
        {
            return false;
        }
        if (testPhrase)
        {
            EndClient(cancel: false);
        }
        if (pending || answered)
        {
            return true;
        }
        long elapsedMilliseconds = api.World.ElapsedMilliseconds;
        if (elapsedMilliseconds < readyMs)
        {
            Hint("rest");
            return true;
        }
        BlockPos blockPos = api.World.Player?.CurrentBlockSelection?.Position;
        if (!OreSongRules.IsSeated(entityPlayer, server: false) || blockPos == null || !OreSongRules.InReach(entityPlayer, blockPos, server: false) || !OreSongRules.IsStone(api.World.BlockAccessor.GetBlock(blockPos)))
        {
            Hint("prepare");
            return true;
        }
        StopSounds();
        clientWall = blockPos.Copy();
        clientOrigin = entityPlayer.Pos.XYZ;
        pending = true;
        answered = false;
        waitingNotice = false;
        requestedMs = elapsedMilliseconds;
        requestId = ((requestId == int.MaxValue) ? 1 : (requestId + 1));
        clientChannel.SendPacket(new OreSongRequest
        {
            Id = requestId,
            X = blockPos.X,
            Y = blockPos.Y,
            Z = blockPos.Z
        });
        Hint("settle");
        return true;
    }

    private void OnReply(OreSongReply reply)
    {
        if (capi == null || testPhrase || reply.Id != requestId || (!pending && !answered))
        {
            return;
        }
        listenMs = Math.Clamp(reply.ListenMs, 5000, 60000);
        restMs = Math.Clamp(reply.RestMs, 1000, 10000);
        if (reply.State == "settling")
        {
            return;
        }
        if (reply.State != "answer")
        {
            EndClient(cancel: false);
            if (reply.State != "cancelled")
            {
                Hint(reply.State);
            }
            return;
        }
        if (!pending || !ClientStillListening())
        {
            EndClient(cancel: true);
            return;
        }
        pending = false;
        answered = true;
        answerMs = capi.World.ElapsedMilliseconds;
        voices = reply.Voices ?? Array.Empty<OreSongVoice>();
        voicesPerPhrase = Math.Clamp(reply.MaxVoices, 1, 5);
        spacingMs = Math.Clamp(reply.SpacingMs, 1000, 10000);
        BlockPos blockPos = clientWall;
        if (lastAnsweredWall != null && (lastAnsweredWall.dimension != blockPos.dimension || OreSongPhraseRules.WallMoved(blockPos.X - lastAnsweredWall.X, blockPos.Y - lastAnsweredWall.Y, blockPos.Z - lastAnsweredWall.Z, rotationResetBlocks)))
        {
            phrase = 0;
        }
        lastAnsweredWall = blockPos.Copy();
        if (voices.Length != 0)
        {
            phrase %= voices.Length;
        }
        phraseCount = Math.Min(voicesPerPhrase, voices.Length);
        phraseVoices = OrderedPhrase(phraseCount);
        if (reply.Harmony && harmonyEnabled && phraseVoices.Length != 0)
        {
            SendChoirPhrase();
        }
        playedVoices = 0;
        endOpen = OreSongPhraseRules.EndOpen(reply.MaterialCount, phraseCount, reply.Incomplete);
        endPlayed = false;
        endCueAtMs = Math.Min(OreSongPhraseRules.EndCueStartMs(phraseCount, spacingMs, 4200), listenMs - 950);
        capi.World.Player.TriggerFpAnimation(EnumHandInteract.HeldItemInteract);
        EntityPlayer entity = capi.World.Player.Entity;
        listenEye = new Vec3d(clientOrigin.X + entity.LocalEyePos.X, clientOrigin.Y + entity.LocalEyePos.Y, clientOrigin.Z + entity.LocalEyePos.Z);
        wallSoundAt = (worldAnchor ? new Vec3f((float)blockPos.X + 0.5f, (float)blockPos.InternalY + 0.5f, (float)blockPos.Z + 0.5f) : null);
        StartKnockAndBed();
        if (voices.Length == 0)
        {
            Hint("empty");
        }
    }

    private OreSongVoice[] OrderedPhrase(int count)
    {
        OreSongVoice[] array = new OreSongVoice[count];
        for (int i = 0; i < count; i++)
        {
            array[i] = voices[(phrase + i) % voices.Length];
        }
        return OrderedByNote(array);
    }

    private void SendChoirPhrase()
    {
        OreSongHarmonyVoice[] array = new OreSongHarmonyVoice[phraseVoices.Length];
        for (int i = 0; i < array.Length; i++)
        {
            OreSongVoice oreSongVoice = phraseVoices[i];
            array[i] = new OreSongHarmonyVoice
            {
                Asset = oreSongVoice.Asset,
                Grade = oreSongVoice.Grade,
                Semitone = SemitoneFor(OreSongRules.AssetFor(oreSongVoice.Asset)),
                StartMs = OreSongPhraseRules.VoiceStartMs(i, spacingMs)
            };
        }
        clientChannel?.SendPacket(new OreSongChoirPhrase
        {
            Id = requestId,
            Voices = array
        });
    }

    private void OnPartner(OreSongChoirPartner packet)
    {
        if (capi == null || !harmonyEnabled || testPhrase || !answered || packet.Id != requestId || packet.Voices == null)
        {
            return;
        }
        long elapsedMs = capi.World.ElapsedMilliseconds - answerMs;
        int count = partnerSounds.Count;
        partnerSounds.Add(new List<ILoadedSound>());
        for (int i = 0; i < Math.Min(packet.Voices.Length, 5); i++)
        {
            OreSongHarmonyVoice oreSongHarmonyVoice = packet.Voices[i];
            if (oreSongHarmonyVoice != null && OreSongChoirRules.PartnerVoiceKept(oreSongHarmonyVoice.StartMs, elapsedMs, listenMs))
            {
                partnerVoices.Add(new PartnerVoice(count, oreSongHarmonyVoice));
            }
        }
        partnerVoices.Sort((PartnerVoice a, PartnerVoice b) => a.Voice.StartMs.CompareTo(b.Voice.StartMs));
    }

    private void PlayDuePartnerVoices(long elapsed)
    {
        while (partnerVoices.Count > 0 && elapsed >= partnerVoices[0].Voice.StartMs)
        {
            var (num2, voice) = partnerVoices[0];
            partnerVoices.RemoveAt(0);
            List<ILoadedSound> list = partnerSounds[num2];
            foreach (ILoadedSound item in list)
            {
                if (!item.IsDisposed)
                {
                    item.FadeOutAndStop(voiceFadeSeconds);
                }
            }
            list.Clear();
            PlayPartnerVoice(voice, list);
        }
    }

    private void PlayPartnerVoice(OreSongHarmonyVoice voice, List<ILoadedSound> into)
    {
        if (capi != null)
        {
            string asset = OreSongRules.AssetFor(voice.Asset);
            int semitones = OreSongChoirRules.PartnerSemitones(Math.Clamp(voice.Semitone, -24, 24), harmonySemitones);
            float grade = (float.IsFinite(voice.Grade) ? Math.Clamp(voice.Grade, 0f, 1f) : 0f);
            PlayGradeLayers(into, asset, capi.World.Rand.Next(3), null, BandVolume(1) * partnerVolume, grade, (float)OreSongPhraseRules.PitchFor(semitones), BandClarity(1));
        }
    }

    private void ClearPartners()
    {
        partnerVoices.Clear();
        partnerSounds.Clear();
    }

    private OreSongVoice[] OrderedByNote(OreSongVoice[] selected)
    {
        int num = selected.Length;
        int[] array = new int[num];
        string[] array2 = new string[num];
        for (int i = 0; i < num; i++)
        {
            array2[i] = OreSongRules.AssetFor(selected[i].Asset);
            array[i] = SemitoneFor(array2[i]);
        }
        int[] array3 = OreSongPhraseRules.OrderVoices(array, array2);
        OreSongVoice[] array4 = new OreSongVoice[num];
        for (int j = 0; j < num; j++)
        {
            array4[j] = selected[array3[j]];
        }
        return array4;
    }

    private int SemitoneFor(string asset)
    {
        if (!materialSemitones.TryGetValue(asset, out var value))
        {
            return 0;
        }
        return OreSongPhraseRules.SnapSemitone(value);
    }

    private void StartKnockAndBed()
    {
        Play("knock", wallSoundAt, 0.65f, 1f, 1f);
        bed = Play("stone", wallSoundAt, bedVolume, (float)OreSongPhraseRules.PitchFor(bedSemitones), 1f, loop: true);
        bedStopping = false;
    }

    private void PlayEndCue(bool open)
    {
        int semitones = (open ? endOpenSemitones : endClosedSemitones);
        Play("knock", wallSoundAt, 0.5f, (float)OreSongPhraseRules.PitchFor(semitones), 1f);
    }

    private bool ClientStillListening()
    {
        EntityPlayer? entity = capi?.World.Player?.Entity;
        return entity != null && clientOrigin != null && clientWall != null
            && entity.Pos.Dimension == clientWall.dimension && OreSongRules.IsSeated(entity, false)
            && entity.GetBehavior<PlayerRaceBehavior>()?.Race == PlayerRace.Dwarf
            && entity.Pos.XYZ.SquareDistanceTo(clientOrigin) <= OreSongRules.MoveToleranceSq
            && OreSongRules.IsStone(capi!.World.BlockAccessor.GetBlock(clientWall));
    }

    private void OnClientTick(float dt)
    {
        if (capi == null)
        {
            return;
        }
        playing.RemoveAll((ILoadedSound sound) => sound.IsDisposed);
        if (bed != null && bedStopping && bed.HasStopped)
        {
            DisposeBed();
        }
        if (!pending && !answered)
        {
            return;
        }
        long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
        if (pending)
        {
            if (!ClientStillListening())
            {
                EndClient(cancel: true);
                return;
            }
            if (!waitingNotice && elapsedMilliseconds - requestedMs > 3500)
            {
                Hint("waiting");
                waitingNotice = true;
            }
            if (elapsedMilliseconds - requestedMs > 47000)
            {
                EndClient(cancel: true);
                Hint("unavailable");
            }
            return;
        }
        if (!testPhrase && !ClientStillListening())
        {
            EndClient(cancel: true);
            return;
        }
        if (playedVoices < phraseVoices.Length && elapsedMilliseconds - answerMs >= OreSongPhraseRules.VoiceStartMs(playedVoices, spacingMs))
        {
            foreach (ILoadedSound voiceSound in voiceSounds)
            {
                if (!voiceSound.IsDisposed)
                {
                    voiceSound.FadeOutAndStop(voiceFadeSeconds);
                }
            }
            voiceSounds.Clear();
            PlayVoice(phraseVoices[playedVoices]);
            playedVoices++;
        }
        PlayDuePartnerVoices(elapsedMilliseconds - answerMs);
        if (!endPlayed && elapsedMilliseconds - answerMs >= endCueAtMs)
        {
            endPlayed = true;
            PlayEndCue(endOpen);
        }
        if (elapsedMilliseconds - answerMs >= listenMs)
        {
            if (!testPhrase)
            {
                phrase += phraseCount;
            }
            EndClient(cancel: false);
        }
    }

    private void PlayVoice(OreSongVoice voice, int? semitones = null)
    {
        if (capi != null)
        {
            string text = OreSongRules.AssetFor(voice.Asset);
            int band = Math.Clamp(voice.DistanceBand, 0, 3);
            float num = BandVolume(band);
            float clarity = BandClarity(band);
            float num2 = Math.Clamp(voice.Grade, 0f, 1f);
            int num3 = capi.World.Rand.Next(3);
            float num4 = (float)OreSongPhraseRules.PitchFor(semitones ?? SemitoneFor(text));
            Vec3f at = VoiceAnchor(voice);
            PlayGradeLayers(voiceSounds, text, num3, at, num, num2, num4, clarity);
            Track(voiceSounds, Play($"{text}-{(num3 + 1) % 3}-{(((double)num2 >= 0.5) ? "clear" : "rough")}", at, num * 0.22f * Math.Clamp(voice.Fullness, 0f, 1f), (float)OreSongPhraseRules.ChorusPitch(num4, capi.World.Rand.NextDouble()), clarity));
        }
    }

    private static float BandVolume(int band)
    {
        return band switch
        {
            0 => 0.38f, 
            1 => 0.34f, 
            2 => 0.27f, 
            _ => 0.21f, 
        };
    }

    private static float BandClarity(int band)
    {
        return band switch
        {
            0 => 1f, 
            1 => 0.9f, 
            2 => 0.7f, 
            _ => 0.5f, 
        };
    }

    private void PlayGradeLayers(List<ILoadedSound> into, string asset, int variation, Vec3f? at, float volume, float grade, float pitch, float clarity)
    {
        Track(into, Play($"{asset}-{variation}-rough", at, volume * (1f - grade), pitch, clarity));
        Track(into, Play($"{asset}-{variation}-clear", at, volume * grade, pitch, clarity));
    }

    private static void Track(List<ILoadedSound> into, ILoadedSound? sound)
    {
        if (sound != null)
        {
            into.Add(sound);
        }
    }

    private Vec3f? VoiceAnchor(OreSongVoice voice)
    {
        int val = Math.Clamp(voice.DistanceBand, 0, 3);
        if (listenEye == null)
        {
            return null;
        }
        double num = 4.0;
        if (worldAnchor)
        {
            double num2 = bandDistances[Math.Min(val, bandDistances.Length - 1)];
            num = Math.Clamp(double.IsFinite(num2) ? num2 : ((double)referenceDistance), referenceDistance, 64.0);
        }
        double num3 = (double)voice.Bearing * Math.PI / 6.0;
        return new Vec3f((float)(listenEye.X + Math.Cos(num3) * num), (float)(listenEye.Y + (double)Math.Clamp(voice.Elevation, -1, 1) * num * 0.5), (float)(listenEye.Z + Math.Sin(num3) * num));
    }

    private ILoadedSound? Play(string asset, Vec3f? at, float volume, float pitch, float clarity, bool loop = false)
    {
        if (capi == null || volume * playbackVolume < 0.001f)
        {
            return null;
        }
        float volume2 = Math.Clamp(volume * playbackVolume, 0f, 1f);
        ILoadedSound loadedSound = capi.World.LoadSound(new SoundParams
        {
            Location = new AssetLocation("rfmechanics", "sounds/oresong/" + asset + ".ogg"),
            Position = (at?.Clone() ?? new Vec3f(0f, 0f, 0f)),
            RelativePosition = (at == null),
            ShouldLoop = loop,
            DisposeOnFinish = !loop,
            SoundType = EnumSoundType.Sound,
            Pitch = pitch,
            Volume = volume2,
            ReferenceDistance = (worldAnchor ? referenceDistance : 8f),
            Range = 32f
        });
        if (loadedSound == null)
        {
            return null;
        }
        loadedSound.SetLowPassfiltering(clarity);
        loadedSound.Start();
        if (!loop)
        {
            playing.Add(loadedSound);
        }
        return loadedSound;
    }

    private void Hint(string key)
    {
        if (capi != null && !testPhrase)
        {
            string text = Lang.Get("rfmechanics:oresong-" + key);
            bool flag;
            switch (key)
            {
            case "settle":
            case "waiting":
            case "empty":
                flag = true;
                break;
            default:
                flag = false;
                break;
            }
            if (flag)
            {
                capi.TriggerIngameDiscovery(this, "oresong", text);
            }
            else
            {
                capi.TriggerIngameError(this, "oresong", text);
            }
        }
    }

    private void EndClient(bool cancel)
    {
        if (cancel && !testPhrase && (pending || answered))
        {
            clientChannel?.SendPacket(new OreSongRequest
            {
                Id = requestId,
                Cancel = true
            });
        }
        pending = (answered = false);
        if (!testPhrase)
        {
            readyMs = (capi?.World.ElapsedMilliseconds ?? 0) + restMs;
        }
        testPhrase = false;
        voices = (phraseVoices = Array.Empty<OreSongVoice>());
        FadeOutSounds();
    }

    private void StopSounds()
    {
        foreach (ILoadedSound item in playing)
        {
            if (!item.IsDisposed)
            {
                item.Stop();
                item.Dispose();
            }
        }
        playing.Clear();
        voiceSounds.Clear();
        ClearPartners();
        DisposeBed();
    }

    private void FadeOutSounds()
    {
        foreach (ILoadedSound item in playing)
        {
            if (!item.IsDisposed)
            {
                item.FadeOutAndStop(fadeOutSeconds);
            }
        }
        playing.Clear();
        voiceSounds.Clear();
        ClearPartners();
        if (bed != null && !bedStopping && !bed.IsDisposed)
        {
            bed.FadeOutAndStop(fadeOutSeconds);
            bedStopping = true;
        }
    }

    private void DisposeBed()
    {
        if (bed != null && !bed.IsDisposed)
        {
            bed.Stop();
            bed.Dispose();
        }
        bed = null;
        bedStopping = false;
    }

    private void DisposeClient()
    {
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(clientTickId);
        }
        StopSounds();
        pending = (answered = (testPhrase = false));
        capi = null;
    }
}
