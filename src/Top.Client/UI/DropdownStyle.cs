using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI;

public static class DropdownStyle
{
    public static readonly StringName Menu = "DropdownMenu";

    public static readonly StringName Item = "DropdownMenuItem";

    private const int ItemFontSize = 13;

    private const int MenuContentMargin = Spacing.Space4;

    private const int ItemContentMargin = Spacing.Space8;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var shadow = context.Get(ThemeRegistry.DropdownShadow);
        var menuBox = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.DropdownBackground),
            context.Get(ThemeRegistry.DropdownBorder),
            (int)context.Get(ThemeRegistry.BorderWidth),
            (int)context.Get(ThemeRegistry.WindowRadius),
            MenuContentMargin,
            MenuContentMargin);
        var emptyBox = StyleBoxFactory.CreateEmpty(ItemContentMargin, ItemContentMargin);
        var text = context.Get(ThemeRegistry.TextPrimary);

        menuBox.ShadowColor = context.Get(ThemeRegistry.DropdownShadowColor);
        menuBox.ShadowSize = shadow.Size;
        menuBox.ShadowOffset = shadow.Offset;

        theme.SetTypeVariation(Menu, PanelContainerType);
        theme.SetStylebox("panel", Menu, menuBox);

        theme.SetTypeVariation(Item, ButtonType);
        ButtonStateStyle.SetTextColors(theme, Item, rest: text, hover: text,
            disabled: context.Get(ThemeRegistry.ControlTextDisabled));
        ButtonStateStyle.SetBoxes(theme, Item,
            rest: emptyBox,
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover),
                (int)context.Get(ThemeRegistry.ControlRadius), ItemContentMargin, ItemContentMargin),
            focus: emptyBox);
        theme.SetFont("font", Item, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Item, ItemFontSize);
    }
}
