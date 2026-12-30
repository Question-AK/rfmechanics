using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GoblinMushroomModSystem : ModSystem
{
    private ICoreServerAPI? sapi;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.PlayerNowPlaying += ClearFor;
        api.Event.PlayerRespawn += ClearFor;
    }

    private static void ClearFor(IServerPlayer player)
    {
        if (player.Entity != null)
        {
            GoblinMushroom.Clear(player.Entity);
        }
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.PlayerNowPlaying -= ClearFor;
            sapi.Event.PlayerRespawn -= ClearFor;
        }
        base.Dispose();
    }
}
