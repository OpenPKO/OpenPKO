using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI.Buttons;

public static class SceneMenuItemStyle
{
    public static readonly StringName Item = "SceneMenuItem";

    public static readonly StringName DestructiveItem = "DestructiveSceneMenuItem";

    public const string DiamondBoxName = "diamond";

    private const int FontSize = 42;

    private const int GlyphSpacing = 6;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var emptyBox = StyleBoxFactory.CreateEmpty();
        var diamondShadow = context.Get(ThemeRegistry.SelectionMarkShadow);
        var diamond = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.AccentNormal), StyleBoxFactory.SquareCorner);
        var text = context.Get(ThemeRegistry.SceneTextPrimary);

        diamond.ShadowColor = context.Get(ThemeRegistry.SelectionMarkShadowColor);
        diamond.ShadowSize = diamondShadow.Size;
        diamond.ShadowOffset = diamondShadow.Offset;

        theme.SetTypeVariation(Item, ButtonType);

        ButtonStateStyle.SetTextColors(theme, Item,
            rest: context.Get(ThemeRegistry.SceneTextSecondary),
            hover: text,
            disabled: context.Get(ThemeRegistry.SceneTextDisabled),
            focus: text);
        ButtonStateStyle.SetBoxes(theme, Item, rest: emptyBox, hover: emptyBox, focus: emptyBox);

        theme.SetFont("font", Item, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, GlyphSpacing));
        theme.SetFontSize("font_size", Item, FontSize);
        theme.SetStylebox(DiamondBoxName, Item, diamond);

        var destructive = context.Get(ThemeRegistry.SceneDestructiveText);

        theme.SetTypeVariation(DestructiveItem, Item);
        ButtonStateStyle.SetRestTextColor(theme, DestructiveItem,
            rest: context.Get(ThemeRegistry.SceneTextTertiary),
            focus: destructive);
        ButtonStateStyle.SetHoverTextColor(theme, DestructiveItem, destructive);
        theme.SetStylebox(DiamondBoxName, DestructiveItem,
            StyleBoxFactory.CreateFlat(destructive, StyleBoxFactory.SquareCorner));
    }
}
