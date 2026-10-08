using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI;

public static class BaseControlStyle
{
    public static readonly StringName HBoxGap4 = "HBoxGap4";

    public static readonly StringName HBoxGap8 = "HBoxGap8";

    public static readonly StringName HBoxGap12 = "HBoxGap12";

    public static readonly StringName HBoxGap16 = "HBoxGap16";

    public static readonly StringName HBoxGap24 = "HBoxGap24";

    public static readonly StringName VBoxGap4 = "VBoxGap4";

    public static readonly StringName VBoxGap8 = "VBoxGap8";

    public static readonly StringName VBoxGap12 = "VBoxGap12";

    public static readonly StringName VBoxGap16 = "VBoxGap16";

    public static readonly StringName VBoxGap24 = "VBoxGap24";

    public static readonly StringName Inset8 = "Inset8";

    public static readonly StringName Inset12 = "Inset12";

    public static readonly StringName Inset16 = "Inset16";

    public static readonly StringName Inset20 = "Inset20";

    public static readonly StringName Inset24 = "Inset24";

    private static readonly StringName HBoxType = "HBoxContainer";

    private static readonly StringName VBoxType = "VBoxContainer";

    private static readonly StringName MarginType = "MarginContainer";

    private static readonly string[] MarginNames = ["margin_left", "margin_top", "margin_right", "margin_bottom"];

    private static readonly GapVariation[] Gaps =
    [
        new GapVariation(HBoxGap4, HBoxType, Spacing.Space4),
        new GapVariation(HBoxGap8, HBoxType, Spacing.Space8),
        new GapVariation(HBoxGap12, HBoxType, Spacing.Space12),
        new GapVariation(HBoxGap16, HBoxType, Spacing.Space16),
        new GapVariation(HBoxGap24, HBoxType, Spacing.Space24),
        new GapVariation(VBoxGap4, VBoxType, Spacing.Space4),
        new GapVariation(VBoxGap8, VBoxType, Spacing.Space8),
        new GapVariation(VBoxGap12, VBoxType, Spacing.Space12),
        new GapVariation(VBoxGap16, VBoxType, Spacing.Space16),
        new GapVariation(VBoxGap24, VBoxType, Spacing.Space24)
    ];

    private static readonly InsetVariation[] Insets =
    [
        new InsetVariation(Inset8, Spacing.Space8),
        new InsetVariation(Inset12, Spacing.Space12),
        new InsetVariation(Inset16, Spacing.Space16),
        new InsetVariation(Inset20, Spacing.Space20),
        new InsetVariation(Inset24, Spacing.Space24)
    ];

    public static void Build(Theme theme, ThemeContext context)
    {
        foreach (var gap in Gaps)
        {
            AddGapVariation(theme, gap);
        }

        foreach (var inset in Insets)
        {
            AddInsetVariation(theme, inset);
        }
    }

    private static void AddGapVariation(Theme theme, GapVariation gap)
    {
        theme.SetTypeVariation(gap.Name, gap.BaseType);
        theme.SetConstant("separation", gap.Name, gap.Step);
    }

    private static void AddInsetVariation(Theme theme, InsetVariation inset)
    {
        theme.SetTypeVariation(inset.Name, MarginType);

        foreach (var marginName in MarginNames)
        {
            theme.SetConstant(marginName, inset.Name, inset.Step);
        }
    }

    private record GapVariation(StringName Name, StringName BaseType, int Step);

    private record InsetVariation(StringName Name, int Step);
}
