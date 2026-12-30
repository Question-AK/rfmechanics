using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class ElfMoveSongRenderer : ModSystem
{
    private const int SlotId = 41102;

    private static readonly int MarkColor = ColorUtil.ToRgba(56, 200, 255, 220);

    private static readonly int GhostColor = ColorUtil.ToRgba(88, 236, 228, 196);

    private const double DefaultHintSeconds = 8.0;

    private readonly List<BlockPos> positions = new List<BlockPos>();

    private readonly List<int> colors = new List<int>();

    private ICoreClientAPI? capi;

    private ElfMoveReason hintReason;

    private BlockPos? hintPos;

    private BlockPos? markPos;

    private long hintUntilMs;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Network.GetChannel("rfmechanics:elf-move-song-v1").SetMessageHandler<ElfMoveSongMessage>(OnMessage);
        api.Event.LeaveWorld += Clear;
    }

    internal string? HintLine(BlockPos pos)
    {
        string text = ElfMoveSongRules.LangKey(hintReason);
        if (text == null || capi == null || capi.World.ElapsedMilliseconds >= hintUntilMs)
        {
            return null;
        }
        if (!Same(hintPos, pos) && !Same(markPos, pos))
        {
            return null;
        }
        return Lang.Get(text);
    }

    private static bool Same(BlockPos? a, BlockPos b)
    {
        if (a != null && a.X == b.X && a.Y == b.Y)
        {
            return a.Z == b.Z;
        }
        return false;
    }

    private void OnMessage(ElfMoveSongMessage message)
    {
        markPos = (message.HasMark ? new BlockPos(message.MarkX, message.MarkY, message.MarkZ, message.Dimension) : null);
        hintReason = (ElfMoveReason)message.Reason;
        hintPos = new BlockPos(message.HintX, message.HintY, message.HintZ, message.Dimension);
        double num = RFMechanicsModSystem.Config?.ElfMoveSongHintSeconds ?? 8.0;
        if (!double.IsFinite(num) || num <= 0.0)
        {
            num = 8.0;
        }
        hintUntilMs = capi.World.ElapsedMilliseconds + (long)(num * 1000.0);
        positions.Clear();
        colors.Clear();
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config == null || config.EnableElfMoveSong)
        {
            if (message.HasMark)
            {
                positions.Add(new BlockPos(message.MarkX, message.MarkY, message.MarkZ, message.Dimension));
                colors.Add(MarkColor);
            }
            if (message.HasGhost)
            {
                positions.Add(new BlockPos(message.GhostX, message.GhostY, message.GhostZ, message.Dimension));
                colors.Add(GhostColor);
            }
        }
        Draw();
    }

    private void Draw()
    {
        IPlayer player = capi?.World.Player;
        if (player != null)
        {
            capi.World.HighlightBlocks(player, 41102, positions, colors);
        }
    }

    private void Clear()
    {
        positions.Clear();
        colors.Clear();
        hintReason = ElfMoveReason.None;
        markPos = null;
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.LeaveWorld -= Clear;
        }
        base.Dispose();
    }
}
