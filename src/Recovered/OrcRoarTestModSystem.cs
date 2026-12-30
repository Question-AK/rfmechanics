using System;
using System.Globalization;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class OrcRoarTestModSystem : ModSystem
{
    private const double SoonSeconds = 5.0;

    private ICoreServerAPI? sapi;

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        if (Mod.Info.Version != null && Mod.Info.Version.Contains("-dev"))
        {
            sapi = api;
            api.ChatCommands.Create("orcroartest").WithDescription("Orc roar test: cooldown clear|soon resets both roar cooldowns; far <blocks> plays a far roar to you from a random bearing.").RequiresPlayer()
                .RequiresPrivilege(Privilege.controlserver)
                .BeginSubCommand("cooldown")
                .WithDescription("cooldown clear: both roar cooldowns ready now. cooldown soon: both ready in 5 seconds.")
                .IgnoreAdditionalArgs()
                .HandleWith(Cooldown)
                .EndSubCommand()
                .BeginSubCommand("far")
                .WithDescription("far <blocks>: a far roar to you only, from that many blocks away on a random bearing.")
                .IgnoreAdditionalArgs()
                .HandleWith(Far)
                .EndSubCommand();
        }
    }

    private TextCommandResult Cooldown(TextCommandCallingArgs args)
    {
        string text = args.RawArgs.PopWord();
        if (!(args.Caller.Player is IServerPlayer { Entity: not null } serverPlayer))
        {
            return TextCommandResult.Error("No player.");
        }
        OrcRoar modSystem = sapi.ModLoader.GetModSystem<OrcRoar>();
        if (text == "clear")
        {
            modSystem.ClearCooldowns(serverPlayer);
            return TextCommandResult.Success("Roar sound and Frenzy cooldowns cleared.");
        }
        if (text == "soon")
        {
            modSystem.CooldownsReadyIn(serverPlayer, 5.0);
            return TextCommandResult.Success("Roar sound and Frenzy cooldowns end in " + 5.0.ToString("0.##", CultureInfo.InvariantCulture) + " seconds.");
        }
        return TextCommandResult.Error("Usage: /orcroartest cooldown clear|soon");
    }

    private TextCommandResult Far(TextCommandCallingArgs args)
    {
        if (!double.TryParse(args.RawArgs.PopWord(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !(result > 0.0) || result > 10000.0)
        {
            return TextCommandResult.Error("Usage: /orcroartest far <blocks>");
        }
        if (!(args.Caller.Player is IServerPlayer { Entity: not null } serverPlayer))
        {
            return TextCommandResult.Error("No player.");
        }
        double num = sapi.World.Rand.NextDouble() * Math.PI * 2.0;
        Vec3d vec3d = serverPlayer.Entity.Pos.XYZ.Add(0.0, serverPlayer.Entity.LocalEyePos.Y, 0.0);
        double[] array = OrcRoarRules.OnBearing(vec3d.X, vec3d.Y, vec3d.Z, num, result);
        OrcRoar.SendFar(sapi, serverPlayer, new Vec3d(array[0], array[1], array[2]), OrcRoar.StepOf(serverPlayer.Entity));
        int num2 = (int)Math.Round(num * 180.0 / Math.PI) % 360;
        return TextCommandResult.Success("Far roar sent from " + result.ToString("0.##", CultureInfo.InvariantCulture) + " blocks, bearing " + num2 + " degrees.");
    }
}
