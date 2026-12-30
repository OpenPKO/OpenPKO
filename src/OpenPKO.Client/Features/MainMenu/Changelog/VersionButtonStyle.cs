using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public static class VersionButtonStyle
{
    public static readonly StringName Button = "VersionButton";

    private const int FontSize = 15;

    private const int FocusHorizontalExpandMargin = Spacing.Space8;

    private const int FocusVerticalExpandMargin = Spacing.Space4;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var rest = context.Get(ThemeRegistry.SceneTextSecondary);
        var hover = context.Get(ThemeRegistry.SceneTextPrimary);
        var pressed = context.Get(ThemeRegistry.SceneAccentText);
        var focusBox = FocusRing.CreateForScene(context, context.Get(ThemeRegistry.ControlRadius));

        focusBox.ExpandMarginLeft = FocusHorizontalExpandMargin;
        focusBox.ExpandMarginRight = FocusHorizontalExpandMargin;
        focusBox.ExpandMarginTop = FocusVerticalExpandMargin;
        focusBox.ExpandMarginBottom = FocusVerticalExpandMargin;

        theme.SetTypeVariation(Button, ButtonType);

        ButtonStates.SetTextColors(theme, Button, rest: rest, hover: hover, disabled: rest);
        theme.SetColor("font_pressed_color", Button, pressed);
        theme.SetColor("font_hover_pressed_color", Button, pressed);

        ButtonStates.SetBoxes(theme, Button,
            rest: CreateUnderline(context, context.Get(ThemeRegistry.SceneHeaderDivider)),
            hover: CreateUnderline(context, hover),
            focus: focusBox);
        theme.SetStylebox("pressed", Button, CreateUnderline(context, pressed));

        theme.SetFont("font", Button, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("font_size", Button, FontSize);
    }

    private static StyleBoxFlat CreateUnderline(ThemeContext context, Color color)
    {
        var box = StyleBoxFactory.CreateFlat(Colors.Transparent, StyleBoxFactory.SquareCorner);

        box.DrawCenter = false;
        box.BorderColor = color;
        box.BorderWidthBottom = context.Get(ThemeRegistry.BorderWidth);

        return box;
    }
}
