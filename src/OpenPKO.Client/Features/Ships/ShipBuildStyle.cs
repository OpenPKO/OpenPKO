using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Ships;

public static class ShipBuildStyle
{
    public static readonly StringName PartRow = "ShipBuildPartRow";

    public static readonly StringName ToggledPartRow = "ToggledShipBuildPartRow";

    public static readonly StringName Key = "ShipBuildKey";

    public static readonly StringName PartValue = "ShipBuildPartValue";

    public static readonly StringName Stats = "ShipBuildStats";

    public static readonly StringName StatKey = "ShipBuildStatKey";

    public static readonly StringName StatValue = "ShipBuildStatValue";

    public static readonly StringName StatChange = "ShipBuildStatChange";

    public static readonly StringName ErrorStatChange = "ErrorShipBuildStatChange";

    public static readonly StringName StatBar = "ShipBuildStatBar";

    public static readonly StringName Cost = "ShipBuildCost";

    public static readonly StringName CostChange = "ShipBuildCostChange";

    public static readonly StringName SuccessCostChange = "SuccessShipBuildCostChange";

    public static readonly StringName TrackName = "track";

    public static readonly StringName FillName = "fill";

    public static readonly StringName GainName = "gain";

    public static readonly StringName LossName = "loss";

    private const int PartRowHorizontalMargin = Spacing.Space4;

    private const int StatsTopMargin = Spacing.Space12;

    private const int KeyFontSize = 13;

    private const int PartValueFontSize = 14;

    private const int StatFontSize = 12;

    private const int CostFontSize = 14;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        var rowRadius = context.Get(ThemeRegistry.RowRadius);

        theme.SetTypeVariation(PartRow, PanelContainerType);
        theme.SetStylebox("panel", PartRow,
            StyleBoxFactory.CreateFlat(Colors.Transparent, rowRadius, PartRowHorizontalMargin));

        theme.SetTypeVariation(ToggledPartRow, PartRow);
        theme.SetStylebox("panel", ToggledPartRow, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.ControlBackgroundToggled), rowRadius, PartRowHorizontalMargin));

        theme.SetTypeVariation(Stats, PanelContainerType);
        theme.SetStylebox("panel", Stats, StyleBoxFactory.CreateTopDivider(
            context.Get(ThemeRegistry.WindowDivider), context.Get(ThemeRegistry.BorderWidth), StatsTopMargin));

        theme.SetTypeVariation(StatBar, ControlType);
        theme.SetColor(TrackName, StatBar, context.Get(ThemeRegistry.HudBarTrack));
        theme.SetColor(FillName, StatBar, context.Get(ThemeRegistry.AccentNormal));
        theme.SetColor(GainName, StatBar, context.Get(ThemeRegistry.StatusSuccess));
        theme.SetColor(LossName, StatBar, context.Get(ThemeRegistry.StatusError));

        LabelStyleFactory.Add(theme, Key, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), KeyFontSize);
        LabelStyleFactory.Add(theme, PartValue, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), PartValueFontSize);
        LabelStyleFactory.Add(theme, StatKey, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), StatFontSize);
        LabelStyleFactory.Add(theme, StatValue, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), StatFontSize);
        LabelStyleFactory.Add(theme, StatChange, context.Get(ThemeRegistry.StatusSuccess),
            context.Get(ThemeRegistry.Mono, FontWeight.Regular), StatFontSize);
        LabelStyleFactory.AddVariant(theme, ErrorStatChange, StatChange, context.Get(ThemeRegistry.StatusError));
        LabelStyleFactory.Add(theme, Cost, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), CostFontSize);
        LabelStyleFactory.Add(theme, CostChange, context.Get(ThemeRegistry.StatusError),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), StatFontSize);
        LabelStyleFactory.AddVariant(theme, SuccessCostChange, CostChange, context.Get(ThemeRegistry.StatusSuccess));
    }
}
