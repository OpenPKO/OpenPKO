using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI.Buttons;

public static class SceneActionStyle
{
    public static readonly StringName Action = "SceneAction";

    public static readonly StringName DestructiveAction = "DestructiveSceneAction";

    private const int FontSize = 24;

    private const int GlyphSpacing = 3;

    private const int FocusHorizontalExpandMargin = Spacing.Space8;

    private const int FocusVerticalExpandMargin = Spacing.Space4;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var emptyBox = StyleBoxFactory.CreateEmpty();
        var focusBox = FocusStyle.CreateForScene(context, context.Get(ThemeRegistry.ControlRadius));

        focusBox.ExpandMarginLeft = FocusHorizontalExpandMargin;
        focusBox.ExpandMarginRight = FocusHorizontalExpandMargin;
        focusBox.ExpandMarginTop = FocusVerticalExpandMargin;
        focusBox.ExpandMarginBottom = FocusVerticalExpandMargin;

        theme.SetTypeVariation(Action, ButtonType);

        ButtonStateStyle.SetTextColors(theme, Action,
            rest: context.Get(ThemeRegistry.SceneTextSecondary),
            hover: context.Get(ThemeRegistry.SceneTextPrimary),
            disabled: context.Get(ThemeRegistry.SceneTextDisabled));
        ButtonStateStyle.SetBoxes(theme, Action, rest: emptyBox, hover: emptyBox, focus: focusBox);

        theme.SetFont("font", Action, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, GlyphSpacing));
        theme.SetFontSize("font_size", Action, FontSize);

        theme.SetTypeVariation(DestructiveAction, Action);
        ButtonStateStyle.SetHoverTextColor(theme, DestructiveAction, context.Get(ThemeRegistry.SceneDestructiveText));
    }
}
