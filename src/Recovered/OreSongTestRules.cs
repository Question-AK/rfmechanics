using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace rfmechanics;

public static class OreSongTestRules
{
    public const string UnknownCode = "unknown";

    public const string ClosedWord = "closed";

    public const string Usage = ".oresongtest <code> [semitones] | phrase [closed] <code> ... | end open|closed | list | reload";

    public static string[] Tokens(string raw)
    {
        if (raw == null)
        {
            return new string[0];
        }
        return raw.ToLowerInvariant().Split(new char[2] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
    }

    public static string[] Codes(IEnumerable<KeyValuePair<string, int>> table)
    {
        List<string> list = new List<string>();
        foreach (KeyValuePair<string, int> item in table)
        {
            if (item.Key != "unknown")
            {
                list.Add(item.Key);
            }
        }
        list.Add("unknown");
        return list.ToArray();
    }

    public static string ListLine(string code, int semitones)
    {
        return string.Format(CultureInfo.InvariantCulture, "{0}  {1}", code, semitones);
    }

    public static string[] ListLines(IEnumerable<KeyValuePair<string, int>> table)
    {
        Dictionary<string, int> dictionary = new Dictionary<string, int>();
        foreach (KeyValuePair<string, int> item in table)
        {
            dictionary[item.Key] = item.Value;
        }
        string[] array = Codes(table);
        string[] array2 = new string[array.Length];
        for (int i = 0; i < array.Length; i++)
        {
            dictionary.TryGetValue(array[i], out var value);
            array2[i] = ListLine(array[i], OreSongPhraseRules.SnapSemitone(value));
        }
        return array2;
    }

    public static string SettingsLine(int bedSemitones, double bedVolume, int endOpenSemitones, int endClosedSemitones, int spacingMs)
    {
        CultureInfo invariantCulture = CultureInfo.InvariantCulture;
        InlineArray5<object> buffer = default;
        buffer[0] = bedSemitones;
        buffer[1] = bedVolume;
        buffer[2] = endOpenSemitones;
        buffer[3] = endClosedSemitones;
        buffer[4] = spacingMs;
        return string.Format((IFormatProvider?)invariantCulture, "bed {0} semitones at volume {1:0.###}; end cue open {2}, closed {3}; voice spacing {4} ms (OreSongVoiceSpacingMs is a server key: the client shows the last value the server sent)", (ReadOnlySpan<object?>)buffer);
    }

    public static string UnknownCodeReply(string code, string[] listLines)
    {
        return "Unknown material code '" + code + "'. Valid codes:\n" + string.Join("\n", listLines);
    }

    public static string ReloadReply(int materialCount)
    {
        return string.Format(CultureInfo.InvariantCulture, "Reloaded the client keys from ModConfig/rfmechanics.json; {0} materials in the table. Server keys are not reloaded and need a server restart: OreSongVoiceSpacingMs, OreSongListenMaxMs, OreSongMaterialWeights, OreSongBandPenalty and the range keys.", materialCount);
    }

    public static OreSongTestRequest ParseVoice(string[] tokens, ICollection<string> validCodes, string[] listLines)
    {
        OreSongTestRequest oreSongTestRequest = new OreSongTestRequest();
        if (tokens.Length == 0 || tokens.Length > 2)
        {
            return Fail(oreSongTestRequest, "Usage: .oresongtest <code> [semitones] | phrase [closed] <code> ... | end open|closed | list | reload");
        }
        if (!validCodes.Contains(tokens[0]))
        {
            return Fail(oreSongTestRequest, UnknownCodeReply(tokens[0], listLines));
        }
        oreSongTestRequest.Codes = new string[1] { tokens[0] };
        if (tokens.Length == 2)
        {
            if (!int.TryParse(tokens[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result))
            {
                return Fail(oreSongTestRequest, "Semitones must be a whole number, not '" + tokens[1] + "'.");
            }
            oreSongTestRequest.Semitones = result;
        }
        oreSongTestRequest.Valid = true;
        return oreSongTestRequest;
    }

    public static OreSongTestRequest ParsePhrase(string[] tokens, ICollection<string> validCodes, string[] listLines, int maxCodes)
    {
        OreSongTestRequest oreSongTestRequest = new OreSongTestRequest();
        int num = ((tokens.Length != 0 && tokens[0] == "closed") ? 1 : 0);
        oreSongTestRequest.Closed = num == 1;
        int num2 = tokens.Length - num;
        if (num2 < 1)
        {
            return Fail(oreSongTestRequest, "Usage: .oresongtest <code> [semitones] | phrase [closed] <code> ... | end open|closed | list | reload");
        }
        if (num2 > maxCodes)
        {
            return Fail(oreSongTestRequest, string.Format(CultureInfo.InvariantCulture, "A phrase takes at most {0} codes.", maxCodes));
        }
        oreSongTestRequest.Codes = new string[num2];
        for (int i = 0; i < num2; i++)
        {
            string text = tokens[num + i];
            if (!validCodes.Contains(text))
            {
                return Fail(oreSongTestRequest, UnknownCodeReply(text, listLines));
            }
            oreSongTestRequest.Codes[i] = text;
        }
        oreSongTestRequest.Valid = true;
        return oreSongTestRequest;
    }

    public static bool TryParseEnd(string[] tokens, out bool closed)
    {
        closed = false;
        if (tokens.Length != 1)
        {
            return false;
        }
        if (tokens[0] == "closed")
        {
            closed = true;
            return true;
        }
        return tokens[0] == "open";
    }

    private static OreSongTestRequest Fail(OreSongTestRequest request, string error)
    {
        request.Valid = false;
        request.Error = error;
        return request;
    }
}
