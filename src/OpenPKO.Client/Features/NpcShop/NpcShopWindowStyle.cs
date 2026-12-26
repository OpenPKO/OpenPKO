using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.NpcShop;

public static class NpcShopWindowStyle
{
    public static readonly StringName TabRow = "NpcShopWindowTabRow";

    public static readonly StringName DropRing = "NpcShopWindowDropRing";

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var tabRow = StyleBoxFactory.CreateFlat(Colors.Transparent, StyleBoxFactory.SquareCorner);

        tabRow.DrawCenter = false;
        tabRow.BorderColor = context.Get(ThemeRegistry.WindowDivider);
        tabRow.BorderWidthBottom = context.Get(ThemeRegistry.BorderWidth);

        theme.SetTypeVariation(TabRow, PanelContainerType);
        theme.SetStylebox("panel", TabRow, tabRow);

        theme.SetTypeVariation(DropRing, PanelType);
        theme.SetStylebox("panel", DropRing, FocusRing.Create(context, context.Get(ThemeRegistry.WindowRadius)));
    }
}
