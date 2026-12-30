using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace rfmechanics;

internal static class ElfWispCommands
{
    private const string AnchorUsage = "Usage: .rfwispanchor [hover|drift] | light | clear";

    private const double AuditionVolume = 0.6;

    private const string ChimeUsage = "Usage: .rfwispchime list | <n|path> [volume] | use <n|path> | volume <0..1> | clear";

    internal static void Register(ICoreClientAPI api, ElfWispVisuals visuals, WatchfulnessRenderer renderer)
    {
        CommandArgumentParsers parsers = api.ChatCommands.Parsers;
        api.ChatCommands.Create("rfwispreload").WithDescription("Reload elfwisps.json from the rfmechanics:config/ assets.").HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs _) =>
        {
            string text = visuals.Reload(out var ok);
            text += " (A ZIP mod reloads its packed copy; edit a folder mod to see changes.)";
            return (!ok) ? TextCommandResult.Error(text) : TextCommandResult.Success(text);
        }));
        api.ChatCommands.Create("rfwisppreset").WithDescription("Switch the elf wisp preset or light preset (soft, strong, off) from elfwisps.json.").WithArgs(parsers.OptionalWord("name"))
            .HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs args) =>
            {
                string message = visuals.Use((args[0] as string) ?? "", out var ok);
                return (!ok) ? TextCommandResult.Error(message) : TextCommandResult.Success(message);
            }));
        api.ChatCommands.Create("rfwispspawn").WithDescription("Spawn 1-64 ambient wisps 6-12 blocks ahead, skipping interval and cap.").WithArgs(parsers.OptionalInt("count", 1))
            .HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs args) => renderer.SpawnAmbient(Math.Clamp((int)args[0], 1, 64))));
        api.ChatCommands.Create("rfwispstats").WithDescription("Show wisp counts and frame timings over the last 120 frames.").HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs _) => TextCommandResult.Success(renderer.Stats())));
        api.ChatCommands.Create("rfwispforce").WithDescription("Force season, moon or patience for wisps: season <spring|summer|autumn|winter|off>, moon <0..1|off>, patience <0..1|off>, clear.").WithArgs(parsers.OptionalWord("what"), parsers.OptionalWord("value"))
            .HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs args) => Force(visuals, args[0] as string, args[1] as string)));
        api.ChatCommands.Create("rfwisplight").WithDescription("Force point lights on the nearest n live wisps (0 = none), ignoring the shine roll and daylight; no number ends it.").WithArgs(parsers.OptionalInt("count", -1))
            .HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs args) => renderer.ForceLights((int)args[0])));
        api.ChatCommands.Create("rfwisplighttest").WithDescription("Place a pure red point light 3 blocks ahead at eye height for 10 s to check the channel order.").HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs _) => renderer.TestLight()));
        api.ChatCommands.Create("rfwispchime").WithDescription("Audition the wisp awareness phrase: list | <n|path> [volume] | use <n|path> | volume <0..1> | clear.").WithArgs(parsers.OptionalWord("what"), parsers.OptionalWord("value"))
            .HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs args) => Chime(api, visuals, renderer, args[0] as string, args[1] as string)));
        api.ChatCommands.Create("rfwispanchor").WithDescription("Place a test wisp fixed 4 blocks ahead at eye height (up to 8): [hover|drift] | light | clear.").WithArgs(parsers.OptionalWord("what"))
            .HandleWith(ElfWatchDebug.Gated(api, (TextCommandCallingArgs args) => Anchor(renderer, args[0] as string)));
    }

    private static TextCommandResult Anchor(WatchfulnessRenderer renderer, string? what)
    {
        string text = what?.ToLowerInvariant();
        if (text != null && (text == null || text.Length != 0))
        {
            switch (text)
            {
            case "hover":
                break;
            case "drift":
                return renderer.PlaceAnchor(drifts: true);
            case "light":
                return renderer.ToggleAnchorLights();
            case "clear":
                return renderer.ClearAnchors();
            default:
                return TextCommandResult.Error("Usage: .rfwispanchor [hover|drift] | light | clear");
            }
        }
        return renderer.PlaceAnchor(drifts: false);
    }

    private static string ChimeState(ElfWispVisuals visuals)
    {
        ElfWispChimeSettings chime = visuals.Current.Chime;
        return $"sounds {string.Join(", ", chime.Sounds)}, volume {chime.Volume:0.##}";
    }

    private static bool TryPick(ICoreClientAPI api, ElfWispVisuals visuals, string text, out string sound, out string error)
    {
        sound = "";
        error = "";
        if (ElfWispChimeRules.IsIndex(text))
        {
            IReadOnlyList<(string, string)> chimeCandidates = visuals.ChimeCandidates;
            int num = ElfWispChimeRules.CandidateIndex(text, chimeCandidates.Count);
            if (num < 0)
            {
                error = ((chimeCandidates.Count == 0) ? "elfwisps.json lists no chimeCandidates; give an asset path instead." : $"No candidate {text}; .rfwispchime list shows 1..{chimeCandidates.Count}.");
                return false;
            }
            sound = chimeCandidates[num].Item1;
            return true;
        }
        if (!ElfWispChimes.TryResolve(api.Assets, text, out AssetLocation location))
        {
            error = "No sound found at '" + text + "'. Nothing played.";
            return false;
        }
        sound = location.ToString();
        return true;
    }

    private static TextCommandResult Chime(ICoreClientAPI api, ElfWispVisuals visuals, WatchfulnessRenderer renderer, string? what, string? value)
    {
        string text = what?.ToLowerInvariant();
        if (text != null && (text == null || text.Length != 0))
        {
            switch (text)
            {
            case "list":
                break;
            case "clear":
                visuals.SessionChimeSound = null;
                visuals.SessionChimeVolume = null;
                visuals.ReapplyChime();
                return TextCommandResult.Success("Chime overrides cleared; " + ChimeState(visuals) + ".");
            case "volume":
            {
                if (value == null || !ElfWispChimeRules.TryVolume(value, out var volume2) || volume2 < 0.0 || volume2 > 1.0)
                {
                    return TextCommandResult.Error("Volume needs a number from 0 to 1. Usage: .rfwispchime list | <n|path> [volume] | use <n|path> | volume <0..1> | clear");
                }
                visuals.SessionChimeVolume = volume2;
                visuals.ReapplyChime();
                return TextCommandResult.Success("Chime volume override for this session; " + ChimeState(visuals) + ". .rfwispreload or a restart drops it.");
            }
            case "use":
            {
                if (value == null)
                {
                    return TextCommandResult.Error("Usage: .rfwispchime list | <n|path> [volume] | use <n|path> | volume <0..1> | clear");
                }
                if (!TryPick(api, visuals, value, out string sound2, out string error2))
                {
                    return TextCommandResult.Error(error2);
                }
                visuals.SessionChimeSound = sound2;
                visuals.ReapplyChime();
                return TextCommandResult.Success("Chime sound override for this session; " + ChimeState(visuals) + ". .rfwispreload or a restart drops it.");
            }
            default:
            {
                if (!TryPick(api, visuals, what, out string sound, out string error))
                {
                    return TextCommandResult.Error(error);
                }
                double volume = 0.6;
                if (value != null && (!ElfWispChimeRules.TryVolume(value, out volume) || volume < 0.0 || volume > 1.0))
                {
                    return TextCommandResult.Error("Volume needs a number from 0 to 1. Usage: .rfwispchime list | <n|path> [volume] | use <n|path> | volume <0..1> | clear");
                }
                if (!renderer.AuditionChime(sound, volume, out string failure))
                {
                    return TextCommandResult.Error(failure + " Sound: " + sound + ".");
                }
                return TextCommandResult.Success($"Played the wisp phrase 4 blocks ahead with {sound} at volume {volume:0.##} (current season, no cooldown).");
            }
            }
        }
        StringBuilder stringBuilder = new StringBuilder("Wisp chime: " + ChimeState(visuals));
        if (visuals.SessionChimeSound != null || visuals.SessionChimeVolume.HasValue)
        {
            stringBuilder.Append(" (session override; .rfwispchime clear drops it)");
        }
        IReadOnlyList<(string, string)> chimeCandidates = visuals.ChimeCandidates;
        for (int i = 0; i < chimeCandidates.Count; i++)
        {
            StringBuilder stringBuilder2 = stringBuilder;
            StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 3, stringBuilder2);
            handler.AppendLiteral("\n");
            handler.AppendFormatted(i + 1);
            handler.AppendLiteral(". ");
            handler.AppendFormatted(chimeCandidates[i].Item1);
            handler.AppendFormatted((chimeCandidates[i].Item2.Length > 0) ? (" - " + chimeCandidates[i].Item2) : "");
            stringBuilder2.Append(ref handler);
        }
        return TextCommandResult.Success(stringBuilder.ToString());
    }

    private static TextCommandResult Force(ElfWispVisuals visuals, string? what, string? value)
    {
        what = what?.ToLowerInvariant();
        value = value?.ToLowerInvariant();
        switch (what)
        {
        case "clear":
            visuals.ClearForces();
            return TextCommandResult.Success("Wisp overrides cleared.");
        case "season":
        {
            if (value == "off")
            {
                visuals.ForceSeason = null;
                return TextCommandResult.Success("Season override off.");
            }
            if (!Enum.TryParse<ElfSeason>(value, ignoreCase: true, out var result2) || !Enum.IsDefined(typeof(ElfSeason), result2))
            {
                return TextCommandResult.Error("Usage: .rfwispforce season <spring|summer|autumn|winter|off> | moon <0..1|off> | patience <0..1|off> | clear");
            }
            visuals.ForceSeason = result2;
            return TextCommandResult.Success($"Wisp season forced to {result2}.");
        }
        case "moon":
        case "patience":
        {
            if (value == "off")
            {
                if (what == "moon")
                {
                    visuals.ForceMoon = null;
                }
                else
                {
                    visuals.ForcePatience = null;
                }
                return TextCommandResult.Success(what + " override off.");
            }
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !(result >= 0.0) || !(result <= 1.0))
            {
                return TextCommandResult.Error("Usage: .rfwispforce season <spring|summer|autumn|winter|off> | moon <0..1|off> | patience <0..1|off> | clear");
            }
            if (what == "moon")
            {
                visuals.ForceMoon = result;
            }
            else
            {
                visuals.ForcePatience = result;
            }
            return TextCommandResult.Success($"Wisp {what} forced to {result:0.##}.");
        }
        default:
            return TextCommandResult.Error("Usage: .rfwispforce season <spring|summer|autumn|winter|off> | moon <0..1|off> | patience <0..1|off> | clear");
        }
    }
}
