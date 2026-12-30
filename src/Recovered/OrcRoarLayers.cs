using System.Globalization;

namespace rfmechanics;

public static class OrcRoarLayers
{
    public const string Default = "A";

    public const string BearAggro = "game:sounds/creature/bear/aggro";

    public const string WolfHowl = "game:sounds/creature/wolf/howl1";

    public const int MaxTestStep = 3;

    public static readonly string[] Versions = new string[11]
    {
        "A", "B", "C", "D", "E", "F", "G", "H", "I", "J",
        "K"
    };

    public static readonly string[][] Candidates = new string[8][]
    {
        new string[4] { "D", "21", "zatar", "3.00" },
        new string[4] { "E", "22", "Dinsfire", "3.00" },
        new string[4] { "F", "23", "marc3122", "3.00" },
        new string[4] { "G", "24", "HecticFace455", "3.00" },
        new string[4] { "H", "25", "JalynCatbtg", "3.00" },
        new string[4] { "I", "26", "colorsCrimsonTears", "1.87" },
        new string[4] { "J", "27", "_justMonke_", "3.00" },
        new string[4] { "K", "28", "lauramellis", "1.50" }
    };

    private static readonly float[] TestStepPitches = new float[4] { 1f, 0.9f, 0.8f, 0.7f };

    public static OrcSoundLayer[] For(string version)
    {
        string text = Normalize(version);
        if (!(text == "B"))
        {
            if (text == "C")
            {
                return new OrcSoundLayer[2]
                {
                    new OrcSoundLayer("game:sounds/creature/bear/aggro", 0.75f, 1f, 0),
                    new OrcSoundLayer("game:sounds/creature/wolf/howl1", 0.8f, 0.5f, 220)
                };
            }
            string text2 = Normalize(version);
            for (int i = 0; i < Candidates.Length; i++)
            {
                if (Candidates[i][0] == text2)
                {
                    return new OrcSoundLayer[1]
                    {
                        new OrcSoundLayer("rfmechanics:sounds/orc/roar-cand-" + Candidates[i][1], 1f, 1f, 0)
                    };
                }
            }
            return new OrcSoundLayer[1]
            {
                new OrcSoundLayer("game:sounds/creature/bear/aggro", 0.7f, 1f, 0)
            };
        }
        return new OrcSoundLayer[2]
        {
            new OrcSoundLayer("game:sounds/creature/bear/aggro", 0.85f, 1f, 0),
            new OrcSoundLayer("game:sounds/creature/wolf/howl1", 1f, 0.45f, 300)
        };
    }

    public static bool IsKnown(string version)
    {
        string text = Normalize(version);
        for (int i = 0; i < Versions.Length; i++)
        {
            if (Versions[i] == text)
            {
                return true;
            }
        }
        return false;
    }

    public static float TestStepPitch(int step)
    {
        if (step < 0)
        {
            step = 0;
        }
        if (step > 3)
        {
            step = 3;
        }
        return TestStepPitches[step];
    }

    public static string[] ListLines()
    {
        string[] array = new string[Versions.Length + 1];
        array[0] = "roar versions (layers play together, pitch x step pitch; .orcsound roar <version> [step 0-" + 3 + "]):";
        for (int i = 0; i < Versions.Length; i++)
        {
            OrcSoundLayer[] array2 = For(Versions[i]);
            string text = "  " + Versions[i] + ":";
            for (int j = 0; j < array2.Length; j++)
            {
                OrcSoundLayer orcSoundLayer = array2[j];
                text = text + ((j == 0) ? " " : " + ") + orcSoundLayer.Asset + " (pitch " + Number(orcSoundLayer.Pitch) + ", volume " + Number(orcSoundLayer.Volume) + ", +" + orcSoundLayer.DelayMs + " ms)";
            }
            for (int k = 0; k < Candidates.Length; k++)
            {
                if (Candidates[k][0] == Versions[i])
                {
                    text = text + " - " + Candidates[k][2] + ", " + Candidates[k][3] + " s, CC0";
                }
            }
            array[i + 1] = text;
        }
        return array;
    }

    private static string Normalize(string version)
    {
        return (version ?? "").Trim().ToUpperInvariant();
    }

    private static string Number(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
