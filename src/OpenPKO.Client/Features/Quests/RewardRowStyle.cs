using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Quests;

public static class RewardRowStyle
{
    public static readonly StringName Row = "RewardRow";

    public static readonly StringName SelectableRow = "SelectableRewardRow";

    public static readonly StringName Name = "RewardRowName";

    public static readonly StringName Count = "RewardRowCount";

    public static readonly StringName Amount = "RewardRowAmount";

    private const int NameFontSize = 14;

    private const int CountFontSize = 12;

    private const int AmountFontSize = 14;

    private const int HorizontalContentMargin = Spacing.Space4;

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);
        var rest = StyleBoxFactory.CreateEmpty(HorizontalContentMargin);

        LabelStyleFactory.Add(theme, Name, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), NameFontSize);
        LabelStyleFactory.Add(theme, Count, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), CountFontSize);
        LabelStyleFactory.Add(theme, Amount, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), AmountFontSize);

        theme.SetTypeVariation(Row, PressablePanelStyle.PressablePanel);
        ButtonStates.SetBoxes(theme, Row, rest, rest, StyleBoxFactory.CreateEmpty());

        theme.SetTypeVariation(SelectableRow, Row);
        ButtonStates.SetBoxes(theme, SelectableRow,
            rest: rest,
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover), radius,
                HorizontalContentMargin),
            focus: FocusRing.Create(context, radius));
        theme.SetStylebox("pressed", SelectableRow,
            StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.ControlBackgroundToggled),
                context.Get(ThemeRegistry.AccentNormal), context.Get(ThemeRegistry.BorderWidth), radius,
                HorizontalContentMargin));
    }
}
