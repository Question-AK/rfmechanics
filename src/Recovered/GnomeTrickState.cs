using Vintagestory.API.Common;

namespace rfmechanics;

public static class GnomeTrickState
{
    internal const string SelectedKey = "rfgnome-trick";

    internal const string LastTrickKey = "rfgnome-lasttrickms";

    public static string GetSelected(EntityPlayer player)
    {
        return player.WatchedAttributes.GetString("rfgnome-trick", "noise");
    }

    public static void SetSelected(EntityPlayer player, string code)
    {
        player.WatchedAttributes.SetString("rfgnome-trick", code);
        player.WatchedAttributes.MarkPathDirty("rfgnome-trick");
    }

    public static bool CooldownReady(EntityPlayer player, double seconds)
    {
        long num = player.WatchedAttributes.GetLong("rfgnome-lasttrickms", long.MinValue);
        if (num == long.MinValue)
        {
            return true;
        }
        long elapsedMilliseconds = player.World.ElapsedMilliseconds;
        if (elapsedMilliseconds >= num)
        {
            return (double)(elapsedMilliseconds - num) >= seconds * 1000.0;
        }
        return true;
    }

    public static void StampCooldown(EntityPlayer player)
    {
        player.WatchedAttributes.SetLong("rfgnome-lasttrickms", player.World.ElapsedMilliseconds);
    }
}
