using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public static class StepperStyle
{
    public static readonly StringName Stepper = "Stepper";

    public static readonly StringName Label = "StepperLabel";

    public static readonly StringName Value = "StepperValue";

    public static readonly StringName Button = "StepperButton";

    private const int LabelFontSize = 14;

    private const int LabelGlyphSpacing = 3;

    private const int ValueFontSize = 24;

    private const int ValueGlyphSpacing = 3;

    private const int IconSize = 30;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LabelType = "Label";

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.RowRadius);

        theme.SetTypeVariation(Stepper, PanelContainerType);
        theme.SetStylebox("panel", Stepper, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.SceneFieldBackground),
            context.Get(ThemeRegistry.SceneRowBorder),
            context.Get(ThemeRegistry.BorderWidth),
            radius));

        theme.SetTypeVariation(Label, LabelType);
        theme.SetColor("font_color", Label, context.Get(ThemeRegistry.SceneTextSecondary));
        theme.SetFont("font", Label, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, LabelGlyphSpacing));
        theme.SetFontSize("font_size", Label, LabelFontSize);

        theme.SetTypeVariation(Value, LabelType);
        theme.SetColor("font_color", Value, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", Value, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, ValueGlyphSpacing));
        theme.SetFontSize("font_size", Value, ValueFontSize);

        var rest = StyleBoxFactory.CreateEmpty();
        var lit = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.SceneControlBackgroundHover), radius);

        theme.SetTypeVariation(Button, ButtonType);
        ButtonStates.SetBoxes(theme, Button, rest: rest, hover: lit, focus: lit);
        ButtonStates.SetTextColors(theme, Button,
            rest: context.Get(ThemeRegistry.SceneAccentText),
            hover: context.Get(ThemeRegistry.SceneAccentText),
            disabled: context.Get(ThemeRegistry.SceneTextDisabled));
        theme.SetFont("font", Button, IconStyle.Font);
        theme.SetFontSize("font_size", Button, IconSize);
    }
}
