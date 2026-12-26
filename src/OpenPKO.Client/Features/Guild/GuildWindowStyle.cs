using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Guild;

public static class GuildWindowStyle
{
    public static readonly StringName Value = "GuildWindowValue";

    public static readonly StringName Number = "GuildWindowNumber";

    public static readonly StringName Gold = "GuildWindowGold";

    public static readonly StringName Empty = "GuildWindowEmpty";

    public static readonly StringName Heading = "GuildWindowHeading";

    public static readonly StringName SortedHeading = "SortedGuildWindowHeading";

    public static readonly StringName HeadingBar = "GuildWindowHeadingBar";

    public static readonly StringName SortArrows = "GuildSortArrows";

    public static readonly StringName Row = "GuildMemberRow";

    public static readonly StringName RowName = "GuildMemberRowName";

    public static readonly StringName OfflineRowName = "OfflineGuildMemberRowName";

    public static readonly StringName RowDetail = "GuildMemberRowDetail";

    public static readonly StringName OfflineRowDetail = "OfflineGuildMemberRowDetail";

    public static readonly StringName RowLevel = "GuildMemberRowLevel";

    public static readonly StringName OfflineRowLevel = "OfflineGuildMemberRowLevel";

    public static readonly StringName OnlineIndicator = "GuildOnlineIndicator";

    public static readonly StringName RowLeaderMark = "GuildMemberRowLeaderMark";

    public static readonly StringName WarRankNumber = "GuildWarRankNumber";

    public static readonly StringName WarName = "GuildWarName";

    public static readonly StringName EmptyWarName = "EmptyGuildWarName";

    public static readonly StringName ClosedWarName = "ClosedGuildWarName";

    public static readonly StringName WarCaption = "GuildWarCaption";

    public static readonly StringName OnlineColorName = "online_color";

    public static readonly StringName OfflineColorName = "offline_color";

    public static readonly StringName SortedArrowColorName = "sorted_arrow_color";

    public static readonly StringName UnsortedArrowColorName = "unsorted_arrow_color";

    private const int ValueFontSize = 14;

    private const int NumberFontSize = 13;

    private const int GoldFontSize = 14;

    private const int EmptyFontSize = 14;

    private const int HeadingFontSize = 11;

    private const int HeadingGlyphSpacing = 2;

    private const int RowNameFontSize = 14;

    private const int RowDetailFontSize = 13;

    private const int RowHorizontalContentMargin = 10;

    private const int WarRankNumberFontSize = 28;

    private const int WarCaptionFontSize = 11;

    private const int WarCaptionGlyphSpacing = 2;

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName ControlType = "Control";

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        BuildDetails(theme, context);
        BuildHeadings(theme, context);
        BuildRow(theme, context);
        BuildWar(theme, context);
    }

    private static void BuildDetails(Theme theme, ThemeContext context)
    {
        var primary = context.Get(ThemeRegistry.TextPrimary);

        LabelStyleFactory.Add(theme, Value, primary, context.Get(ThemeRegistry.Body, FontWeight.SemiBold),
            ValueFontSize);
        LabelStyleFactory.Add(theme, Number, primary, context.Get(ThemeRegistry.Mono, FontWeight.SemiBold),
            NumberFontSize);
        LabelStyleFactory.Add(theme, Gold, primary, context.Get(ThemeRegistry.Mono, FontWeight.SemiBold),
            GoldFontSize);
        LabelStyleFactory.Add(theme, Empty, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), EmptyFontSize);
    }

    private static void BuildHeadings(Theme theme, ThemeContext context)
    {
        var label = context.Get(ThemeRegistry.TextLabel);
        var accent = context.Get(ThemeRegistry.AccentText);
        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(Heading, ButtonType);
        ButtonStates.SetTextColors(theme, Heading, label, accent, label);
        ButtonStates.SetBoxes(theme, Heading, empty, empty, empty);
        theme.SetFont("font", Heading, context.Get(ThemeRegistry.Caps, FontWeight.Bold, HeadingGlyphSpacing));
        theme.SetFontSize("font_size", Heading, HeadingFontSize);

        theme.SetTypeVariation(SortedHeading, Heading);
        ButtonStates.SetTextColors(theme, SortedHeading, accent, accent, accent);

        theme.SetTypeVariation(SortArrows, ControlType);
        theme.SetColor(SortedArrowColorName, SortArrows, context.Get(ThemeRegistry.AccentNormal));
        theme.SetColor(UnsortedArrowColorName, SortArrows, context.Get(ThemeRegistry.TextDisabled));

        var bar = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.WindowBackground), StyleBoxFactory.SquareCorner,
            RowHorizontalContentMargin + 1);

        bar.BorderColor = context.Get(ThemeRegistry.WindowDivider);
        bar.BorderWidthBottom = context.Get(ThemeRegistry.BorderWidth);

        theme.SetTypeVariation(HeadingBar, PanelContainerType);
        theme.SetStylebox("panel", HeadingBar, bar);
    }

    private static void BuildRow(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);
        var selected = StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.ControlBackgroundToggled),
            context.Get(ThemeRegistry.FocusRing), context.Get(ThemeRegistry.BorderWidth), radius,
            RowHorizontalContentMargin);

        theme.SetTypeVariation(Row, PressablePanelStyle.PressablePanel);
        theme.SetStylebox(PressablePanelStyle.NormalName, Row, StyleBoxFactory.CreateEmpty(RowHorizontalContentMargin));
        theme.SetStylebox(PressablePanelStyle.DisabledName, Row,
            StyleBoxFactory.CreateEmpty(RowHorizontalContentMargin));
        theme.SetStylebox(PressablePanelStyle.HoverName, Row,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover), radius,
                RowHorizontalContentMargin));
        theme.SetStylebox(PressablePanelStyle.PressedName, Row, selected);
        theme.SetStylebox(PressablePanelStyle.HoverPressedName, Row, selected);
        theme.SetStylebox(PressablePanelStyle.FocusName, Row, StyleBoxFactory.CreateEmpty());

        var tertiary = context.Get(ThemeRegistry.TextTertiary);
        var secondary = context.Get(ThemeRegistry.TextSecondary);

        LabelStyleFactory.Add(theme, RowName, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), RowNameFontSize);
        LabelStyleFactory.AddVariant(theme, OfflineRowName, RowName, tertiary);
        LabelStyleFactory.Add(theme, RowDetail, secondary, context.Get(ThemeRegistry.Body, FontWeight.Medium),
            RowDetailFontSize);
        LabelStyleFactory.AddVariant(theme, OfflineRowDetail, RowDetail, tertiary);
        LabelStyleFactory.Add(theme, RowLevel, secondary, context.Get(ThemeRegistry.Mono, FontWeight.SemiBold),
            RowDetailFontSize);
        LabelStyleFactory.AddVariant(theme, OfflineRowLevel, RowLevel, tertiary);

        theme.SetTypeVariation(OnlineIndicator, ControlType);
        theme.SetColor(OnlineColorName, OnlineIndicator, context.Get(ThemeRegistry.StatusSuccess));
        theme.SetColor(OfflineColorName, OnlineIndicator, tertiary);

        var accent = context.Get(ThemeRegistry.AccentNormal);

        theme.SetTypeVariation(RowLeaderMark, ControlType);
        theme.SetColor(NameplateStyle.FillName, RowLeaderMark, accent);
        theme.SetColor(NameplateStyle.OutlineName, RowLeaderMark, accent);
    }

    private static void BuildWar(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, WarRankNumber, context.Get(ThemeRegistry.AccentText),
            context.Get(ThemeRegistry.Display, FontWeight.Bold), WarRankNumberFontSize);
        LabelStyleFactory.Add(theme, WarName, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), RowNameFontSize);
        LabelStyleFactory.AddVariant(theme, EmptyWarName, WarName, context.Get(ThemeRegistry.TextTertiary));
        LabelStyleFactory.AddVariant(theme, ClosedWarName, WarName, context.Get(ThemeRegistry.TextSecondary));
        LabelStyleFactory.Add(theme, WarCaption, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, WarCaptionGlyphSpacing), WarCaptionFontSize);
    }
}
