using System.Globalization;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class OrcBandTestModSystem : ModSystem
{
    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        if (Mod.Info.Version != null && Mod.Info.Version.Contains("-dev"))
        {
            api.ChatCommands.Create("orcbandtest").WithDescription("Orc band test: fade <minutes> puts the Bulky fade that many minutes away.").RequiresPlayer()
                .RequiresPrivilege(Privilege.controlserver)
                .BeginSubCommand("fade")
                .WithDescription("Set the caller's online counter so the Bulky fade is <minutes> away.")
                .IgnoreAdditionalArgs()
                .HandleWith(Fade)
                .EndSubCommand();
        }
    }

    private static TextCommandResult Fade(TextCommandCallingArgs args)
    {
        if (!double.TryParse(args.RawArgs.PopWord() ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
        {
            return TextCommandResult.Error("Usage: /orcbandtest fade <minutes>");
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entityPlayer = args.Caller.Player?.Entity;
        if (config == null || entityPlayer == null)
        {
            return TextCommandResult.Error("No Orc state to change.");
        }
        long fadeMs = OrcBandRules.FadeMs(config.OrcBulkyFadeOnlineHours);
        entityPlayer.WatchedAttributes.SetLong("rf-orc-bulky-online-ms", OrcBandRules.CounterForFade(fadeMs, result));
        return TextCommandResult.Success("Bulky fade is now " + result.ToString("0.##", CultureInfo.InvariantCulture) + " minutes away (capped at the full fade).");
    }
}
