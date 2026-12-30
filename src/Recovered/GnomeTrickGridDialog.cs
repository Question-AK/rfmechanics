using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace rfmechanics;

public sealed class GnomeTrickGridDialog : GuiDialog
{
    private const string GridKey = "grid";

    private const string NameKey = "name";

    private readonly List<SkillItem> items = new List<SkillItem>();

    private readonly List<string> codes = new List<string>();

    private readonly Action<string> onSelect;

    private int hoveredIndex = -1;

    public override string? ToggleKeyCombinationCode => null;

    public override bool UnregisterOnClose => true;

    public GnomeTrickGridDialog(ICoreClientAPI capi, IReadOnlyList<IGnomeTrick> tricks, string selectedCode, Action<string> onSelect)
        : base(capi)
    {
        this.onSelect = onSelect;
        int selected = -1;
        foreach (IGnomeTrick trick in tricks)
        {
            if (trick.Code == selectedCode)
            {
                selected = items.Count;
            }
            codes.Add(trick.Code);
            items.Add(new SkillItem
            {
                Code = new AssetLocation("rfmechanics", trick.Code),
                Name = Lang.Get(trick.LangKey)
            }.WithIcon(capi, IconFor(trick.Code)));
        }
        Compose(selected);
    }

    private static string IconFor(string code)
    {
        if (!(code == "noise"))
        {
            if (code == "falsewall")
            {
                return "wpRuins";
            }
            return "necklace";
        }
        return "wpSpiral";
    }

    private void Compose(int selected)
    {
        int num = Math.Clamp(items.Count, 1, 7);
        int num2 = Math.Max(1, (int)Math.Ceiling((double)items.Count / (double)num));
        double num3 = GuiElementPassiveItemSlot.unscaledSlotSize + GuiElementItemSlotGridBase.unscaledSlotPadding;
        double fixedWidth = Math.Max(240.0, (double)num * num3);
        ElementBounds bounds = ElementBounds.Fixed(0.0, 30.0, fixedWidth, (double)num2 * num3);
        ElementBounds bounds2 = ElementBounds.Fixed(0.0, (double)num2 * num3 + 40.0, fixedWidth, 25.0);
        ElementBounds elementBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        elementBounds.BothSizing = ElementSizing.FitToChildren;
        SingleComposer = capi.Gui.CreateCompo("rfgnometricks", ElementStdBounds.AutosizedMainDialog).AddShadedDialogBG(elementBounds).AddDialogTitleBar(Lang.Get("rfmechanics:gnome-trick-grid-title"), () =>
        {
            TryClose();
        })
            .BeginChildElements(elementBounds)
            .AddSkillItemGrid(items, num, num2, OnSlotClick, bounds, "grid")
            .AddDynamicText((selected >= 0) ? items[selected].Name : "", CairoFont.WhiteSmallishText(), bounds2, "name")
            .EndChildElements()
            .Compose();
        GuiElementSkillItemGrid skillItemGrid = SingleComposer.GetSkillItemGrid("grid");
        skillItemGrid.selectedIndex = selected;
        skillItemGrid.OnSlotOver = OnSlotOver;
    }

    private void OnSlotOver(int index)
    {
        if (index < items.Count && index != hoveredIndex)
        {
            hoveredIndex = index;
            SingleComposer.GetDynamicText("name").SetNewText(items[index].Name);
        }
    }

    private void OnSlotClick(int index)
    {
        onSelect(codes[index]);
        TryClose();
    }

    public override void Dispose()
    {
        foreach (SkillItem item in items)
        {
            item.Dispose();
        }
        base.Dispose();
    }
}
