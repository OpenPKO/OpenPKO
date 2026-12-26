using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.NpcDialogs;

public static class ChoiceRowStyle
{
    public static readonly StringName Row = "ChoiceRow";

    public static readonly StringName Text = "ChoiceRowText";

    public static readonly StringName TextColorName = "text_color";

    public static readonly StringName HoverTextColorName = "text_hover_color";

    public static readonly StringName DisabledTextColorName = "text_disabled_color";

    private const int FontSize = 16;

    private const int HorizontalContentMargin = 10;

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);
        var rest = context.Get(ThemeRegistry.TextSecondary);

        theme.SetTypeVariation(Row, PressablePanelStyle.PressablePanel);
        ButtonStates.SetBoxes(theme, Row,
            rest: StyleBoxFactory.CreateEmpty(HorizontalContentMargin),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover), radius,
                HorizontalContentMargin),
            focus: FocusRing.Create(context, radius));
        theme.SetColor(TextColorName, Row, rest);
        theme.SetColor(HoverTextColorName, Row, context.Get(ThemeRegistry.TextPrimary));
        theme.SetColor(DisabledTextColorName, Row, context.Get(ThemeRegistry.TextDisabled));

        LabelStyleFactory.Add(theme, Text, rest, context.Get(ThemeRegistry.Body, FontWeight.Medium), FontSize);
    }
}
