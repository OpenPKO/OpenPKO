using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Quests;

public static class QuestCardStyle
{
    public static readonly StringName Card = "QuestCard";

    public static readonly StringName CompletedCard = "CompletedQuestCard";

    public static readonly StringName FailedCard = "FailedQuestCard";

    public static readonly StringName Strip = "QuestCardStrip";

    public static readonly StringName EndedStrip = "EndedQuestCardStrip";

    public static readonly StringName Title = "QuestCardTitle";

    public static readonly StringName CompletedTitle = "CompletedQuestCardTitle";

    public static readonly StringName FailedTitle = "FailedQuestCardTitle";

    public static readonly StringName Status = "QuestCardStatus";

    public static readonly StringName CompletedStatus = "CompletedQuestCardStatus";

    public static readonly StringName FailedStatus = "FailedQuestCardStatus";

    public static readonly StringName Chevron = "QuestCardChevron";

    public static readonly StringName Meter = "QuestCardMeter";

    public static readonly StringName MeterClip = "QuestCardMeterClip";

    public static readonly StringName MeterFrame = "QuestCardMeterFrame";

    private const int TitleFontSize = 12;

    private const int TitleGlyphSpacing = 2;

    private const int StatusFontSize = 12;

    private const int ChevronFontSize = 16;

    private const int StripStartMargin = 10;

    private const int StripEndMargin = 6;

    private const int StripRadius = 5;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName ProgressBarType = "ProgressBar";

    private static readonly StringName MarginContainerType = "MarginContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var borderWidth = context.Get(ThemeRegistry.BorderWidth);
        var radius = context.Get(ThemeRegistry.ControlRadius);

        BuildCard(theme, Card, context.Get(ThemeRegistry.CardBackground), context.Get(ThemeRegistry.WindowBorder),
            borderWidth, radius);
        BuildCard(theme, CompletedCard, context.Get(ThemeRegistry.CardBackgroundCompleted),
            context.Get(ThemeRegistry.CardBorderCompleted), borderWidth, radius);
        BuildCard(theme, FailedCard, context.Get(ThemeRegistry.CardBackgroundFailed),
            context.Get(ThemeRegistry.CardBorderFailed), borderWidth, radius);

        var strip = new StyleBoxFlat
        {
            BgColor = context.Get(ThemeRegistry.WindowHeaderBackground),
            CornerRadiusTopLeft = StripRadius,
            CornerRadiusTopRight = StripRadius,
            ContentMarginLeft = StripStartMargin,
            ContentMarginRight = StripEndMargin
        };

        theme.SetTypeVariation(Strip, ButtonType);
        ButtonStates.SetBoxes(theme, Strip, strip, strip, FocusRing.Create(context, StripRadius));

        var endedStrip = StyleBoxFactory.CreateEmpty(StripStartMargin);

        theme.SetTypeVariation(EndedStrip, ButtonType);
        ButtonStates.SetBoxes(theme, EndedStrip, endedStrip, endedStrip, FocusRing.Create(context, StripRadius));

        var titleFont = context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, TitleGlyphSpacing);

        LabelStyleFactory.Add(theme, Title, context.Get(ThemeRegistry.TextTertiary), titleFont, TitleFontSize);
        LabelStyleFactory.AddVariant(theme, CompletedTitle, Title, context.Get(ThemeRegistry.CardTextCompleted));
        LabelStyleFactory.AddVariant(theme, FailedTitle, Title, context.Get(ThemeRegistry.CardTextFailed));

        LabelStyleFactory.Add(theme, Status, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), StatusFontSize);
        LabelStyleFactory.AddVariant(theme, CompletedStatus, Status, context.Get(ThemeRegistry.CardTextCompleted));
        LabelStyleFactory.AddVariant(theme, FailedStatus, Status, context.Get(ThemeRegistry.CardTextFailed));

        LabelStyleFactory.Add(theme, Chevron, context.Get(ThemeRegistry.TextLabel), IconStyle.Font, ChevronFontSize);

        theme.SetTypeVariation(Meter, ProgressBarType);
        theme.SetStylebox("background", Meter,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.WindowDivider), StyleBoxFactory.SquareCorner));
        theme.SetStylebox("fill", Meter,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.HighlightNormal), StyleBoxFactory.SquareCorner));

        BuildMeterClip(theme, borderWidth, radius - borderWidth);
    }

    private static void BuildMeterClip(Theme theme, int borderWidth, int innerRadius)
    {
        theme.SetTypeVariation(MeterFrame, MarginContainerType);
        theme.SetConstant("margin_left", MeterFrame, borderWidth);
        theme.SetConstant("margin_top", MeterFrame, -innerRadius);
        theme.SetConstant("margin_right", MeterFrame, borderWidth);
        theme.SetConstant("margin_bottom", MeterFrame, borderWidth);

        var mask = StyleBoxFactory.CreateFlat(Colors.White, StyleBoxFactory.SquareCorner);

        mask.CornerRadiusBottomLeft = innerRadius;
        mask.CornerRadiusBottomRight = innerRadius;
        mask.ContentMarginTop = innerRadius;

        theme.SetTypeVariation(MeterClip, PanelContainerType);
        theme.SetStylebox("panel", MeterClip, mask);
    }

    private static void BuildCard(Theme theme, StringName card, Color background, Color border, int borderWidth,
        int radius)
    {
        theme.SetTypeVariation(card, PanelContainerType);
        theme.SetStylebox("panel", card, StyleBoxFactory.CreateBordered(background, border, borderWidth, radius));
    }
}
