using System;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;
using Vintagestory.API.Common;

namespace rfmechanics;

// One noninteractive fading line, no panel, input capture, history or pending queue.
internal sealed class RaceFeedbackHud : HudElement
{
    private readonly Vec4f tint = new(1, 1, 1, 0);
    private GuiElementHoverText? label;
    private long shownAt, entityId;
    private PlayerRace race, composedRace;
    internal RaceFeedbackHud(ICoreClientAPI api) : base(api) { }
    public override bool Focusable => false;
    public override bool ShouldReceiveKeyboardEvents() => false;
    public override bool ShouldReceiveMouseEvents() => false;

    internal void Show(string text, long id, PlayerRace forRace)
    {
        if (label == null || composedRace != forRace)
        {
            ClearComposers();
            ElementBounds bounds = ElementBounds.Fixed(EnumDialogArea.CenterMiddle, 0.0, -170.0, 700.0, 40.0);
            double[] color = forRace switch
            {
                PlayerRace.Goblin => new double[4] { 0.706, 0.69, 0.471, 1.0 }, 
                PlayerRace.Orc => new double[4] { 0.529, 0.608, 0.447, 1.0 }, 
                PlayerRace.Elf => new double[4] { 0.761, 0.843, 0.784, 1.0 }, 
                PlayerRace.Halfling => new double[4] { 0.878, 0.682, 0.298, 1.0 }, 
                PlayerRace.Gnome => new double[4] { 0.682, 0.604, 0.784, 1.0 }, 
                _ => new double[4] { 0.784, 0.706, 0.545, 1.0 }, 
            };
            CairoFont font = CairoFont.WhiteMediumText().WithFont((forRace == PlayerRace.Goblin) ? GuiStyle.StandardFontName : GuiStyle.DecorativeFontName).WithColor(color)
                .WithStroke(GuiStyle.DialogBorderColor, 2.0)
                .WithOrientation(EnumTextOrientation.Center);
            SingleComposer = capi.Gui.CreateCompo("rf-racial-feedback", bounds).AddTranspHoverText("", font, 700, ElementBounds.Fixed(0.0, 0.0, 700.0, 40.0), "notice").Compose();
            label = SingleComposer.GetHoverText("notice");
            label.SetFollowMouse(on: false);
            label.SetAutoWidth(on: false);
            label.SetAutoDisplay(on: false);
            label.fillBounds = true;
            label.RenderColor = tint;
            composedRace = forRace;
        }
        label.SetNewText(text);
        label.SetVisible(on: true);
        shownAt = capi.InWorldEllapsedMilliseconds;
        entityId = id;
        race = forRace;
        TryOpen();
    }

    public override void OnRenderGUI(float dt)
    {
        var self = capi.World.Player?.Entity;
        double age = (capi.InWorldEllapsedMilliseconds - shownAt) / 1000.0;
        if (!RaceFeedbackModSystem.HasBehaviorState(self) || self?.Alive != true || self.EntityId != entityId
            || self.GetBehavior<PlayerRaceBehavior>()?.Race != race || age >= 3.6)
        { TryClose(); return; }
        tint.A = (float)Math.Clamp(Math.Min(age / 0.15, (3.6 - age) / 0.65), 0, 1);
        base.OnRenderGUI(dt);
    }
}
