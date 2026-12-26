using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.SeaTrade;

public static class SeaTradeWindowStyle
{
    public static readonly StringName SectionBar = "SeaTradeWindowSectionBar";

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var sectionBar = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.WindowHeaderBackground),
            StyleBoxFactory.SquareCorner);
        var borderWidth = context.Get(ThemeRegistry.BorderWidth);

        sectionBar.BorderColor = context.Get(ThemeRegistry.WindowDivider);
        sectionBar.BorderWidthTop = borderWidth;
        sectionBar.BorderWidthBottom = borderWidth;

        theme.SetTypeVariation(SectionBar, PanelContainerType);
        theme.SetStylebox("panel", SectionBar, sectionBar);
    }
}
