using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Combat;

public static class PlayerMenuStyle
{
    public static readonly StringName TargetName = "PlayerMenuTargetName";

    private const int TargetNameFontSize = 13;

    private const int TargetNameHorizontalContentMargin = Spacing.Space8;

    private const int TargetNameVerticalContentMargin = 6;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, TargetName, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Bold), TargetNameFontSize);
        theme.SetStylebox("normal", TargetName,
            StyleBoxFactory.CreateEmpty(TargetNameHorizontalContentMargin, TargetNameVerticalContentMargin));
    }
}
