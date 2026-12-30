using System;

namespace rfmechanics;

public static class GoblinDaggerRules
{
    public static bool Matches(string[] entries, string code, string toolName, string[] tagNames)
    {
        if (entries == null)
        {
            return false;
        }
        for (int i = 0; i < entries.Length; i++)
        {
            if (EntryMatches(entries[i], code, toolName, tagNames))
            {
                return true;
            }
        }
        return false;
    }

    public static bool EntryMatches(string entry, string code, string toolName, string[] tagNames)
    {
        if (string.IsNullOrEmpty(entry))
        {
            return false;
        }
        if (entry.StartsWith("tag:", StringComparison.Ordinal))
        {
            string text = entry.Substring(4);
            if (text.Length == 0 || tagNames == null)
            {
                return false;
            }
            for (int i = 0; i < tagNames.Length; i++)
            {
                if (string.Equals(tagNames[i], text, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
        if (entry.StartsWith("tool:", StringComparison.Ordinal))
        {
            string text2 = entry.Substring(5);
            if (text2.Length > 0 && toolName != null)
            {
                return string.Equals(toolName, text2, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }
        return code?.StartsWith(entry, StringComparison.Ordinal) ?? false;
    }

    public static bool WantsTags(string[] entries)
    {
        if (entries == null)
        {
            return false;
        }
        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i] != null && entries[i].StartsWith("tag:", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}
