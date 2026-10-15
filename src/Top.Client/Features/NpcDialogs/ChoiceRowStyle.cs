using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.NpcDialogs;

public static class ChoiceRowStyle
{
    public static readonly StringName Row = "ChoiceRow";

    private const int FontSize = 16;

    private const int HorizontalContentMargin = 10;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);

        theme.SetTypeVariation(Row, ButtonType);

        ButtonStates.SetTextColors(theme, Row,
            rest: context.Get(ThemeRegistry.TextSecondary),
            hover: context.Get(ThemeRegistry.TextPrimary),
            disabled: context.Get(ThemeRegistry.TextDisabled));
        ButtonStates.SetBoxes(theme, Row,
            rest: StyleBoxFactory.CreateEmpty(HorizontalContentMargin),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover), radius,
                HorizontalContentMargin),
            focus: FocusRing.Create(context, radius));

        theme.SetFont("font", Row, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Row, FontSize);
    }
}
