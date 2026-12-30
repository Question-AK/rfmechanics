using System.Globalization;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class OrcCarcassTestModSystem : ModSystem
{
    private const double SoonSeconds = 5.0;

    private const float SearchRange = 16f;

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        if (Mod.Info.Version != null && Mod.Info.Version.Contains("-dev"))
        {
            api.ChatCommands.Create("orccarcasstest").WithDescription("Orc carcass test: hold soon puts the nearest held Rent carcass a few seconds from the end of its hold.").RequiresPlayer()
                .RequiresPrivilege(Privilege.controlserver)
                .BeginSubCommand("hold")
                .WithDescription("hold soon: the nearest Rent carcass within 16 blocks ends its hold in 5 seconds.")
                .IgnoreAdditionalArgs()
                .HandleWith(Hold)
                .EndSubCommand();
        }
    }

    private static TextCommandResult Hold(TextCommandCallingArgs args)
    {
        if (args.RawArgs.PopWord() != "soon")
        {
            return TextCommandResult.Error("Usage: /orccarcasstest hold soon");
        }
        IPlayer player = args.Caller.Player;
        if (player?.Entity == null)
        {
            return TextCommandResult.Error("No carcass to change.");
        }
        Entity nearestEntity = player.Entity.World.GetNearestEntity(player.Entity.Pos.XYZ, 16f, 16f, (Entity e) => !e.Alive && OrcSharedCarcass.IsHeld(e));
        if (nearestEntity == null)
        {
            return TextCommandResult.Error("No held Rent carcass within 16 blocks.");
        }
        nearestEntity.WatchedAttributes.SetLong("rf-orc-carcass-hold-until", OrcCarcassRules.SoonHoldUntil(OrcState.NowMs, 5.0));
        return TextCommandResult.Success("The carcass hold now ends in " + 5.0.ToString("0.##", CultureInfo.InvariantCulture) + " seconds.");
    }
}
