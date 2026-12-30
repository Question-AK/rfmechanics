using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class ElfWispChimes
{
    private const float MinAudibleVolume = 0.01f;

    private readonly ICoreClientAPI api;

    private readonly ElfWispChimeGate gate = new ElfWispChimeGate();

    private readonly List<long> pending = new List<long>();

    private double phraseEnds;

    private int lastSound = -1;

    internal ElfWispChimes(ICoreClientAPI api)
    {
        this.api = api;
    }

    internal void Reset()
    {
        gate.Reset();
        phraseEnds = 0.0;
        foreach (long item in pending)
        {
            api.Event.UnregisterCallback(item);
        }
        pending.Clear();
    }

    internal bool Awareness(double now, ElfSeason season, ElfWispChimeSettings settings, double x, double y, double z)
    {
        if (settings.Volume <= 0.0 || !ElfWispChimeRules.HasPosition(x, y, z) || !gate.TryTake(now, settings.Cooldown))
        {
            return false;
        }
        lastSound = ElfWispChimeRules.PickSound(settings.Sounds.Length, lastSound, api.World.Rand.NextDouble());
        Sing(settings.Sounds[lastSound], season, settings, settings.Volume, x, y, z);
        return true;
    }

    internal bool Audition(string sound, ElfSeason season, ElfWispChimeSettings settings, double volume, double x, double y, double z)
    {
        if (volume <= 0.0 || !ElfWispChimeRules.HasPosition(x, y, z))
        {
            return false;
        }
        Sing(sound, season, settings, volume, x, y, z);
        return true;
    }

    internal static bool TryResolve(IAssetManager assets, string text, out AssetLocation location)
    {
        location = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        AssetLocation assetLocation = new AssetLocation(text.Trim());
        if (assetLocation.Path.Length == 0)
        {
            return false;
        }
        location = assetLocation;
        if (assets.Exists(assetLocation) || assets.Exists(new AssetLocation(assetLocation.Domain, assetLocation.Path + ".ogg")))
        {
            return true;
        }
        return assets.GetMany(assetLocation.Path + "/", assetLocation.Domain, loadAsset: false).Count > 0;
    }

    internal bool Playing(double now)
    {
        return now < phraseEnds;
    }

    private void Sing(string sound, ElfSeason season, ElfWispChimeSettings settings, double volume, double x, double y, double z)
    {
        AssetLocation location = new AssetLocation(sound);
        int seed = api.World.Rand.Next();
        int[] array = ElfWispChimeRules.Phrase(season, settings, seed);
        phraseEnds = (double)api.World.ElapsedMilliseconds / 1000.0 + ElfWispChimeRules.PhraseSeconds(settings, seed);
        for (int i = 0; i < array.Length; i++)
        {
            int index = i;
            int semitones = array[i];
            double num = ElfWispChimeRules.NoteDelay(i, settings, seed);
            if (i == 0)
            {
                Note(location, season, settings, volume, semitones, index, seed, x, y, z);
                continue;
            }
            long id = 0L;
            id = api.Event.RegisterCallback((float _) =>
            {
                pending.Remove(id);
                Note(location, season, settings, volume, semitones, index, seed, x, y, z);
            }, (int)(num * 1000.0));
            pending.Add(id);
        }
    }

    private void Note(AssetLocation location, ElfSeason season, ElfWispChimeSettings settings, double volume, int semitones, int index, int seed, double x, double y, double z)
    {
        double level = ElfWispChimeRules.NoteVolume(season, settings, volume, index) * ElfWispChimeRules.VolumeFactor(settings, seed, index);
        Play(location, ElfWispChimeRules.Pitch(semitones), level, settings.Range, x, y, z);
    }

    internal void Play(AssetLocation location, double pitch, double level, double range, double x, double y, double z)
    {
        if (level < 0.009999999776482582)
        {
            return;
        }
        ILoadedSound loadedSound = api.World.LoadSound(new SoundParams
        {
            Location = location,
            Position = new Vec3f((float)x, (float)y, (float)z),
            Pitch = (float)pitch,
            Volume = 0.01f,
            ShouldLoop = false,
            DisposeOnFinish = true,
            Range = (float)range
        });
        if (loadedSound == null)
        {
            return;
        }
        float duration = (float)ElfSongVoiceRules.NoteAttackSeconds(0.8);
        float fade = (float)ElfSongVoiceRules.NoteFadeSeconds(0.8);
        loadedSound.Start();
        loadedSound.FadeTo((float)level, duration, (ILoadedSound rising) =>
        {
            if (!rising.IsDisposed)
            {
                rising.FadeOutAndStop(fade);
            }
        });
    }
}
