using System.Collections.Generic;
using System.Globalization;

namespace rfmechanics;

public static class OrcSoundCandidates
{
    public const string Breath = "breath";

    public const string Roar = "roar";

    public const string Stomach = "stomach";

    public const double MinPitch = 0.25;

    public const double MaxPitch = 2.0;

    public const string Usage = ".orcsound <asset or list number> [pitch], .orcsound roar <version> [step 0-3], or .orcsound list";

    public static readonly string[] Groups = new string[3] { "breath", "roar", "stomach" };

    public static readonly OrcSoundCandidate[] All = new OrcSoundCandidate[21]
    {
        new OrcSoundCandidate("feverstonewilds:sounds/direwolf/direwolf-growl", "breath", 3.81, "feverstonewilds 2.1.2"),
        new OrcSoundCandidate("thehunter:sounds/creature/wolffish/growl1", "breath", 2.56, "thehunter 0.2.60"),
        new OrcSoundCandidate("cervinae:sounds/creature/megalocerosgiganteus/grunt1", "breath", 0.9, "FotSA-Cervinae 0.1.19"),
        new OrcSoundCandidate("cervinae:sounds/creature/megalocerosgiganteus/grunt2", "breath", 0.96, "FotSA-Cervinae 0.1.19"),
        new OrcSoundCandidate("meiolaniidae:sounds/creature/meiolaniidae/hiss1", "breath", 2.21, "FotSA-Meiolaniidae 0.1.13"),
        new OrcSoundCandidate("feverstonewilds:sounds/cockatrice/cockatrice-growl", "breath", 1.52, "feverstonewilds 2.1.2"),
        new OrcSoundCandidate("game:sounds/creature/bear/growl1", "breath", 3.89, "vanilla"),
        new OrcSoundCandidate("game:sounds/creature/bear/growl2", "breath", 3.87, "vanilla"),
        new OrcSoundCandidate("game:sounds/creature/hyena/growl", "breath", 3.97, "vanilla"),
        new OrcSoundCandidate("feverstonewilds:sounds/werewolf-howl1", "roar", 7.49, "feverstonewilds 2.1.2"),
        new OrcSoundCandidate("feverstonewilds:sounds/direwolf/direwolf-howl1", "roar", 5.59, "feverstonewilds 2.1.2"),
        new OrcSoundCandidate("fantasycreaturesupdate:sounds/creature/dragon_aggro", "roar", 3.33, "fantasycreaturesupdate 0.8.3"),
        new OrcSoundCandidate("game:sounds/creature/wolf/howl1", "roar", 4.86, "vanilla"),
        new OrcSoundCandidate("game:sounds/creature/bear/aggro", "roar", 0.64, "vanilla"),
        new OrcSoundCandidate("feverstonewilds:sounds/horse/horseeating", "stomach", 2.95, "feverstonewilds 2.1.2"),
        new OrcSoundCandidate("feverstonewilds:sounds/giraffe/giraffeeat", "stomach", 5.41, "feverstonewilds 2.1.2"),
        new OrcSoundCandidate("feverstonewilds:sounds/bison/bisoneating", "stomach", 5.91, "feverstonewilds 2.1.2"),
        new OrcSoundCandidate("cervinae:sounds/creature/carcass", "stomach", 3.02, "FotSA-Cervinae 0.1.19"),
        new OrcSoundCandidate("game:sounds/creature/animal-eat1", "stomach", 1.65, "vanilla"),
        new OrcSoundCandidate("game:sounds/creature/animal-eat2", "stomach", 2.01, "vanilla"),
        new OrcSoundCandidate("rfmechanics:sounds/orc/stomach-growl-1", "stomach", 13.18, "rfmechanics (CC0)")
    };

    public static string[] ListLines()
    {
        List<string> list = new List<string>();
        string[] groups = Groups;
        foreach (string text in groups)
        {
            list.Add(text + ((text == "stomach") ? " (eating sounds as proxies)" : "") + ":");
            for (int j = 0; j < All.Length; j++)
            {
                OrcSoundCandidate orcSoundCandidate = All[j];
                if (!(orcSoundCandidate.Group != text))
                {
                    list.Add("  " + (j + 1) + ". " + orcSoundCandidate.Asset + " (" + orcSoundCandidate.Seconds.ToString("0.00", CultureInfo.InvariantCulture) + " s, " + orcSoundCandidate.Source + ")");
                }
            }
        }
        return list.ToArray();
    }

    public static bool TryResolve(string argument, out string asset, out string error)
    {
        asset = "";
        error = "";
        string text = (argument ?? "").Trim();
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
        {
            if (result >= 1 && result <= All.Length)
            {
                asset = All[result - 1].Asset;
                return true;
            }
            error = "No candidate " + result + "; the list runs 1 to " + All.Length + ".";
            return false;
        }
        int num = text.IndexOf(':');
        if (num <= 0 || num == text.Length - 1)
        {
            error = "Name the asset with its domain, for example game:sounds/creature/wolf/howl1, or use a list number.";
            return false;
        }
        asset = text;
        return true;
    }

    public static bool TryParsePitch(string text, out float pitch)
    {
        pitch = 1f;
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
        {
            return false;
        }
        if (double.IsNaN(result) || double.IsInfinity(result) || result < 0.25 || result > 2.0)
        {
            return false;
        }
        pitch = (float)result;
        return true;
    }
}
