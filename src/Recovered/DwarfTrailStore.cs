using System.Collections.Generic;
using System.IO;
using System.Text;

namespace rfmechanics;

public static class DwarfTrailStore
{
    private const int MaxPartLength = 64;

    private static string Sanitise(string part)
    {
        if (part == null)
        {
            part = "";
        }
        StringBuilder stringBuilder = new StringBuilder();
        string text = part;
        foreach (char c in text)
        {
            bool flag = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
            stringBuilder.Append(flag ? c : '_');
        }
        string text2 = stringBuilder.ToString();
        if (text2.Length <= 64)
        {
            return text2;
        }
        return text2.Substring(0, 64);
    }

    public static string FileName(string serverAddress, string worldId, string playerUid)
    {
        return Sanitise(serverAddress) + "__" + Sanitise(worldId) + "__" + Sanitise(playerUid) + ".trail";
    }

    public static void Save(string path, List<TrailPoint> trail)
    {
        string directoryName = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directoryName))
        {
            Directory.CreateDirectory(directoryName);
        }
        File.WriteAllText(path, DwarfTrailRules.Serialize(trail));
    }

    public static List<TrailPoint> Load(string path)
    {
        if (!File.Exists(path))
        {
            return new List<TrailPoint>();
        }
        return DwarfTrailRules.Deserialize(File.ReadAllText(path));
    }
}
