using Godot;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.MainMenu.Lists;

public static class ListActionRowStyle
{
    public static readonly StringName Row = "ListActionRow";

    public const string DashColorName = "dash_color";

    public const string DashLengthName = "dash_length";

    public const string DashCornerRadiusName = "dash_corner_radius";

    private const int FontSize = 18;

    private const int GlyphSpacing = 3;

    private const int DashLength = 4;

    private const int HorizontalContentMargin = Spacing.Space16;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.RowRadius);

        theme.SetTypeVariation(Row, ButtonType);

        ButtonStates.SetTextColors(theme, Row,
            rest: context.Get(ThemeRegistry.SceneTextSecondary),
            hover: context.Get(ThemeRegistry.SceneTextPrimary),
            disabled: context.Get(ThemeRegistry.SceneTextDisabled));
        ButtonStates.SetBoxes(theme, Row,
            rest: StyleBoxFactory.CreateEmpty(horizontalMargin: HorizontalContentMargin),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.SceneControlBackgroundHover), radius,
                horizontalMargin: HorizontalContentMargin),
            focus: FocusRing.CreateForScene(context, radius));

        theme.SetColor(DashColorName, Row, context.Get(ThemeRegistry.SceneRowBorderDashed));
        theme.SetConstant(DashLengthName, Row, DashLength);
        theme.SetConstant(DashCornerRadiusName, Row, radius);

        theme.SetFont("font", Row, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, GlyphSpacing));
        theme.SetFontSize("font_size", Row, FontSize);
    }
}
