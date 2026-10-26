using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Maps.Views;

public static class NpcListRowStyle
{
    public static readonly StringName Row = "NpcListRow";

    public static readonly StringName Title = "NpcListRowTitle";

    public static readonly StringName Detail = "NpcListRowDetail";

    public static readonly StringName Level = "NpcListRowLevel";

    public static readonly StringName Coordinates = "NpcListRowCoordinates";

    private const int HorizontalContentMargin = 10;

    private const int TitleFontSize = 14;

    private const int DetailFontSize = 11;

    private const int DetailGlyphSpacing = 2;

    private const int LevelFontSize = 13;

    private const int CoordinatesFontSize = 12;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);
        var text = context.Get(ThemeRegistry.TextPrimary);

        theme.SetTypeVariation(Row, ButtonType);
        ButtonStates.SetBoxes(theme, Row,
            rest: StyleBoxFactory.CreateEmpty(HorizontalContentMargin),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover), radius,
                HorizontalContentMargin),
            focus: FocusRing.Create(context, radius));

        LabelStyleFactory.Add(theme, Title, text, context.Get(ThemeRegistry.Body, FontWeight.SemiBold), TitleFontSize);
        LabelStyleFactory.Add(theme, Detail, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, DetailGlyphSpacing), DetailFontSize);
        LabelStyleFactory.Add(theme, Level, text, context.Get(ThemeRegistry.Caps, FontWeight.Bold), LevelFontSize);
        LabelStyleFactory.Add(theme, Coordinates, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), CoordinatesFontSize);
        MapWindowStyle.SetLevelColors(theme, Level, context, text);
    }
}
