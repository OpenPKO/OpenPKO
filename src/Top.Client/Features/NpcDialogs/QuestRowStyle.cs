using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.NpcDialogs;

public static class QuestRowStyle
{
    public static readonly StringName Row = "QuestRow";

    public static readonly StringName Title = "QuestRowTitle";

    public static readonly StringName DisabledTitle = "DisabledQuestRowTitle";

    public static readonly StringName Status = "QuestRowStatus";

    public static readonly StringName ReadyStatus = "ReadyQuestRowStatus";

    public static readonly StringName NewStatus = "NewQuestRowStatus";

    public static readonly StringName InProgressStatus = "InProgressQuestRowStatus";

    public static readonly StringName FailedStatus = "FailedQuestRowStatus";

    public static readonly StringName ReadyMark = "ReadyQuestRowMark";

    public static readonly StringName NewMark = "NewQuestRowMark";

    public static readonly StringName InProgressMark = "InProgressQuestRowMark";

    public static readonly StringName FailedMark = "FailedQuestRowMark";

    public static readonly StringName PinMark = "QuestRowPinMark";

    private const int TitleFontSize = 16;

    private const int StatusFontSize = 12;

    private const int StatusGlyphSpacing = 2;

    private const int MarkBorderWidth = 2;

    private const int PinMarkFontSize = 16;

    private const int HorizontalContentMargin = 10;

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName LabelType = "Label";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);
        var accent = context.Get(ThemeRegistry.AccentNormal);

        theme.SetTypeVariation(Row, ButtonType);
        ButtonStates.SetBoxes(theme, Row,
            rest: StyleBoxFactory.CreateEmpty(HorizontalContentMargin),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover), radius,
                HorizontalContentMargin),
            focus: FocusRing.Create(context, radius));

        theme.SetTypeVariation(Title, LabelType);
        theme.SetColor("font_color", Title, context.Get(ThemeRegistry.TextPrimary));
        theme.SetFont("font", Title, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Title, TitleFontSize);

        theme.SetTypeVariation(DisabledTitle, Title);
        theme.SetColor("font_color", DisabledTitle, context.Get(ThemeRegistry.TextSecondary));

        theme.SetTypeVariation(Status, LabelType);
        theme.SetFont("font", Status, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, StatusGlyphSpacing));
        theme.SetFontSize("font_size", Status, StatusFontSize);

        BuildStatus(theme, ReadyStatus, context.Get(ThemeRegistry.AccentText));
        BuildStatus(theme, NewStatus, context.Get(ThemeRegistry.TextTertiary));
        BuildStatus(theme, InProgressStatus, context.Get(ThemeRegistry.TextLabel));
        BuildStatus(theme, FailedStatus, context.Get(ThemeRegistry.StatusError));

        BuildMark(theme, ReadyMark, StyleBoxFactory.CreateFlat(accent, StyleBoxFactory.SquareCorner));
        BuildMark(theme, NewMark, CreateOutlineMark(accent));
        BuildMark(theme, InProgressMark, CreateOutlineMark(context.Get(ThemeRegistry.TextPlaceholder)));
        BuildMark(theme, FailedMark, CreateOutlineMark(context.Get(ThemeRegistry.StatusError)));

        LabelStyleFactory.Add(theme, PinMark, context.Get(ThemeRegistry.TextTertiary), IconStyle.Font, PinMarkFontSize);
    }

    private static void BuildStatus(Theme theme, StringName status, Color color)
    {
        theme.SetTypeVariation(status, Status);
        theme.SetColor("font_color", status, color);
    }

    private static void BuildMark(Theme theme, StringName mark, StyleBox box)
    {
        theme.SetTypeVariation(mark, PanelType);
        theme.SetStylebox("panel", mark, box);
    }

    private static StyleBoxFlat CreateOutlineMark(Color color)
    {
        var box = StyleBoxFactory.CreateBordered(Colors.Transparent, color, MarkBorderWidth,
            StyleBoxFactory.SquareCorner);

        box.DrawCenter = false;

        return box;
    }
}
