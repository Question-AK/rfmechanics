using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public static class GnomeBurst
{
    internal const string StatSource = "rf-gnome-burst";

    internal const string LastBurstKey = "rfgnome-burstms";

    internal static readonly AssetLocation Sound = new AssetLocation("game", "sounds/player/throw");

    internal static readonly AssetLocation CallSound = new AssetLocation("rfmechanics", "sounds/gnome/gnome-call");

    internal static bool TryStart(IServerPlayer player)
    {
        EntityPlayer entity = player.Entity;
        if (entity == null)
        {
            return false;
        }
        return entity.World.Api.ModLoader.GetModSystem<GnomeBurstModSystem>()?.TryStart(player) == true;
    }

    internal static RFMechanicsConfig? Config(IWorldAccessor world)
    {
        return world.Api.ModLoader.GetModSystem<GnomeBurstModSystem>()?.Config;
    }
}
