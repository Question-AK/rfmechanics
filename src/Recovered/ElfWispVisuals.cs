using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace rfmechanics;

internal sealed class ElfWispVisuals
{
    private static readonly AssetLocation File = new AssetLocation("rfmechanics", "config/elfwisps.json");

    private const string DefaultPreset = "default";

    private readonly ICoreClientAPI api;

    private JObject? presets;

    private string filePreset = "default";

    private string? chosen;

    private const string DefaultLightPreset = "soft";

    private const string LightScaleKey = "wispLightScale";

    private JObject? lightPresets;

    private string fileLightPreset = "soft";

    private string? chosenLight;

    internal ElfSeason? ForceSeason;

    internal double? ForceMoon;

    internal double? ForcePatience;

    internal string? SessionChimeSound;

    internal double? SessionChimeVolume;

    private readonly List<(string Sound, string Note)> chimeCandidates = new List<(string, string)>();

    internal ElfWispValues Current { get; private set; } = ElfWispValues.Defaults();

    internal string ActivePreset => chosen ?? filePreset;

    internal string ActiveLightPreset => chosenLight ?? fileLightPreset;

    internal double LightScale { get; private set; } = 1.0;

    internal IReadOnlyList<(string Sound, string Note)> ChimeCandidates => chimeCandidates;

    internal IEnumerable<string> PresetNames => presets?.Properties().Select((JProperty p) => p.Name) ?? new string[1] { "default" };

    internal IEnumerable<string> LightPresetNames => lightPresets?.Properties().Select((JProperty p) => p.Name) ?? Enumerable.Empty<string>();

    internal ElfWispVisuals(ICoreClientAPI api)
    {
        this.api = api;
        Load(out var _);
    }

    internal void ClearForces()
    {
        ForceSeason = null;
        ForceMoon = (ForcePatience = null);
    }

    internal void ReapplyChime()
    {
        Apply(new List<string>(), out var _);
    }

    internal string Reload(out bool ok)
    {
        SessionChimeSound = null;
        SessionChimeVolume = null;
        api.Assets.Reload(new AssetLocation("rfmechanics", "config/"));
        return Load(out ok);
    }

    internal string Use(string name, out bool ok)
    {
        if (presets?[name] is JObject)
        {
            chosen = name;
        }
        else
        {
            if (!(lightPresets?[name] is JObject))
            {
                ok = false;
                return $"No preset '{name}'. Presets: {string.Join(", ", PresetNames)}. Light presets: {string.Join(", ", LightPresetNames)}";
            }
            chosenLight = name;
        }
        return Apply(new List<string>(), out ok);
    }

    private string Load(out bool ok)
    {
        List<string> list = new List<string>();
        presets = null;
        filePreset = "default";
        lightPresets = null;
        fileLightPreset = "soft";
        chimeCandidates.Clear();
        try
        {
            IAsset asset = api.Assets.TryGet(File);
            if (asset == null)
            {
                list.Add("file not found");
            }
            else
            {
                JObject jObject = JObject.Parse(asset.ToText());
                presets = jObject["presets"] as JObject;
                if (presets == null)
                {
                    list.Add("no \"presets\" object");
                }
                if (jObject["activePreset"] is JValue { Type: JTokenType.String } jValue)
                {
                    filePreset = (string?)(JToken?)jValue;
                }
                lightPresets = jObject["lightPresets"] as JObject;
                if (jObject["activeLightPreset"] is JValue { Type: JTokenType.String } jValue2)
                {
                    fileLightPreset = (string?)(JToken?)jValue2;
                }
                LoadChimeCandidates(jObject["chimeCandidates"] as JArray, list);
            }
        }
        catch (Exception ex)
        {
            presets = null;
            list.Add("parse error: " + ex.Message);
        }
        return Apply(list, out ok);
    }

    private string Apply(List<string> problems, out bool ok)
    {
        bool flag = problems.Count > 0;
        string text = ActivePreset;
        JObject jObject = presets?["default"] as JObject;
        JObject jObject2 = presets?[text] as JObject;
        if (presets != null && jObject == null)
        {
            problems.Add("no \"default\" preset");
        }
        if (presets != null && jObject2 == null)
        {
            problems.Add("no preset '" + text + "', using default");
            chosen = null;
            text = (filePreset = "default");
            jObject2 = jObject;
        }
        if (presets != null)
        {
            foreach (JProperty item in presets.Properties())
            {
                if (!(item.Value is JObject jObject3))
                {
                    continue;
                }
                foreach (JProperty item2 in jObject3.Properties())
                {
                    if (!ElfWispValues.IsKey(item2.Name))
                    {
                        problems.Add("unknown key " + item.Name + "." + item2.Name);
                    }
                }
            }
        }
        Current = ElfWispValues.Build(jObject2, jObject, problems, out var fromFile);
        ApplyChimeSound(Current.Chime, problems);
        ApplySongSound(Current.Song, problems);
        string value = ApplyLight(problems);
        ok = !flag;
        string text2 = $"Elf wisps: preset '{text}', {fromFile}/{ElfWispValues.KeyCount} keys from elfwisps.json, light preset '{value}' (scale {LightScale:0.##})";
        if (problems.Count == 0)
        {
            return text2 + ".";
        }
        string text3 = string.Join("; ", problems);
        api.Logger.Warning("[rfmechanics] elfwisps.json: {0}; code defaults fill the rest", text3);
        return text2 + "; " + text3;
    }

    private void LoadChimeCandidates(JArray? list, List<string> problems)
    {
        if (list == null)
        {
            return;
        }
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is JObject jObject && jObject["sound"] is JValue { Type: JTokenType.String } jValue && !string.IsNullOrWhiteSpace((string?)(JToken?)jValue))
            {
                chimeCandidates.Add((((string?)(JToken?)jValue).Trim(), (jObject["note"] is JValue { Type: JTokenType.String } jValue2) ? ((string?)(JToken?)jValue2) : ""));
                continue;
            }
            problems.Add($"chimeCandidates[{i}] needs a \"sound\" path");
        }
    }

    private void ApplyChimeSound(ElfWispChimeSettings chime, List<string> problems)
    {
        List<string> list = new List<string>();
        string[] sounds = chime.Sounds;
        foreach (string text in sounds)
        {
            if (text == "game:sounds/voice/altoflute" || ElfWispChimes.TryResolve(api.Assets, text, out AssetLocation _))
            {
                list.Add(text);
            }
            else
            {
                problems.Add("chimeSounds '" + text + "' not found, dropped from the pool");
            }
        }
        chime.Sounds = ElfWispChimeRules.EffectivePool(SessionChimeSound, list.ToArray());
        chime.Volume = ElfWispChimeRules.EffectiveVolume(SessionChimeVolume, chime.Volume);
    }

    private void ApplySongSound(ElfWispSongSettings song, List<string> problems)
    {
        if (!(song.Sound == "game:sounds/voice/harp") && !ElfWispChimes.TryResolve(api.Assets, song.Sound, out AssetLocation _))
        {
            problems.Add("wispSongSound '" + song.Sound + "' not found, using game:sounds/voice/harp");
            song.Sound = "game:sounds/voice/harp";
        }
    }

    private string ApplyLight(List<string> problems)
    {
        LightScale = 1.0;
        string activeLightPreset = ActiveLightPreset;
        if (lightPresets == null)
        {
            return activeLightPreset;
        }
        foreach (JProperty item in lightPresets.Properties())
        {
            if (presets?[item.Name] != null)
            {
                problems.Add("'" + item.Name + "' is both a preset and a light preset; .rfwisppreset picks the preset");
            }
            if (!(item.Value is JObject jObject))
            {
                continue;
            }
            foreach (JProperty item2 in jObject.Properties())
            {
                if (item2.Name != "wispLightScale")
                {
                    problems.Add("unknown key lightPresets." + item.Name + "." + item2.Name);
                }
            }
        }
        if (!(lightPresets[activeLightPreset] is JObject jObject2))
        {
            problems.Add("no light preset '" + activeLightPreset + "', using scale 1");
            chosenLight = null;
            return fileLightPreset = "soft";
        }
        JValue jValue = jObject2["wispLightScale"] as JValue;
        bool flag;
        if (jValue != null)
        {
            JTokenType type = jValue.Type;
            if ((uint)(type - 6) <= 1u)
            {
                flag = true;
                goto IL_0175;
            }
        }
        flag = false;
        goto IL_0175;
        IL_0175:
        if (flag)
        {
            double num = (double)(JToken)jValue;
            if (num >= 0.0 && !double.IsInfinity(num))
            {
                LightScale = num;
                goto IL_01ed;
            }
        }
        problems.Add($"lightPresets.{activeLightPreset}.{"wispLightScale"} must be a number of 0 or more, using 1");
        goto IL_01ed;
        IL_01ed:
        return activeLightPreset;
    }
}
