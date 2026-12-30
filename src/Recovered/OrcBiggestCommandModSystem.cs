using System;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class OrcBiggestCommandModSystem : ModSystem
{
    private ICoreServerAPI? sapi;

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        IChatCommand chatCommand = api.ChatCommands.Create("orcbiggest").WithDescription("Da Biggest: show the holder, explain the last claim attempt, clear the title, or set <player> as the holder.").RequiresPrivilege(Privilege.controlserver)
            .BeginSubCommand("show")
            .WithDescription("Show the holder, claim time, online hours since the last qualifying Rend and last login.")
            .HandleWith((TextCommandCallingArgs _) => TextCommandResult.Success(Biggest().Show()))
            .EndSubCommand()
            .BeginSubCommand("why")
            .WithDescription("Show the holder and the last Orc Rend that reached Da Biggest: who, prey, volume and why it did or did not claim.")
            .HandleWith((TextCommandCallingArgs _) => TextCommandResult.Success(Biggest().Why()))
            .EndSubCommand()
            .BeginSubCommand("clear")
            .WithDescription("Free the title; the holder shrinks to Bulky now if online, else at next login.")
            .HandleWith((TextCommandCallingArgs _) => (!Biggest().Clear()) ? TextCommandResult.Error("No one holds Da Biggest.") : TextCommandResult.Success("Da Biggest cleared."))
            .EndSubCommand()
            .BeginSubCommand("set")
            .WithDescription("set <player>: give the title to an online Orc.")
            .WithArgs(api.ChatCommands.Parsers.OnlinePlayer("player"))
            .HandleWith(Set)
            .EndSubCommand();
        if (Mod.Info.Version != null && Mod.Info.Version.Contains("-dev"))
        {
            chatCommand.BeginSubCommand("keep").WithDescription("keep soon: the holder's keep timer runs out in 5 seconds of online time.").IgnoreAdditionalArgs()
                .HandleWith((TextCommandCallingArgs args) => Soon(args, Biggest().KeepSoon, "Keep timer ends in 5 seconds of holder online time."))
                .EndSubCommand()
                .BeginSubCommand("absence")
                .WithDescription("absence soon: the holder's last login moves back so the title lapses 5 seconds after logout.")
                .IgnoreAdditionalArgs()
                .HandleWith((TextCommandCallingArgs args) => Soon(args, Biggest().AbsenceSoon, "Absence limit reached in 5 seconds; it lapses while the holder is logged out."))
                .EndSubCommand();
        }
    }

    private OrcBiggest Biggest()
    {
        return sapi.ModLoader.GetModSystem<OrcBiggest>();
    }

    private TextCommandResult Set(TextCommandCallingArgs args)
    {
        if (!(args[0] is IServerPlayer serverPlayer))
        {
            return TextCommandResult.Error("No such online player.");
        }
        string text = Biggest().Set(serverPlayer);
        if (text != null)
        {
            return TextCommandResult.Error(text);
        }
        return TextCommandResult.Success(serverPlayer.PlayerName + " now holds Da Biggest.");
    }

    private static TextCommandResult Soon(TextCommandCallingArgs args, Func<string?> step, string done)
    {
        if (args.RawArgs.PopWord() != "soon")
        {
            return TextCommandResult.Error("Usage: /orcbiggest keep soon | /orcbiggest absence soon");
        }
        string text = step();
        if (text != null)
        {
            return TextCommandResult.Error(text);
        }
        return TextCommandResult.Success(done);
    }
}
