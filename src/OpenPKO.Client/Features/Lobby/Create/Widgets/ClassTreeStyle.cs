using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public static class ClassTreeStyle
{
    public static readonly StringName ClassTree = "ClassTree";

    public static readonly StringName Level = "ClassTreeLevel";

    public static readonly StringName Root = "ClassTreeRoot";

    public static readonly StringName Branch = "ClassTreeBranch";

    public static readonly StringName Advanced = "ClassTreeAdvanced";

    public static readonly StringName HeaderLineColorName = "header_line_color";

    public static readonly StringName BranchLineColorName = "branch_line_color";

    public static readonly StringName AdvancedLineColorName = "advanced_line_color";

    private const int LevelFontSize = 14;

    private const int ClassFontSize = 19;

    private static readonly StringName ControlType = "Control";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(ClassTree, ControlType);
        theme.SetColor(HeaderLineColorName, ClassTree, context.Get(ThemeRegistry.SceneRowBorder));
        theme.SetColor(BranchLineColorName, ClassTree, context.Get(ThemeRegistry.SceneFieldBorder));
        theme.SetColor(AdvancedLineColorName, ClassTree, context.Get(ThemeRegistry.SceneAccentRing));

        theme.SetTypeVariation(Level, LabelType);
        theme.SetColor("font_color", Level, context.Get(ThemeRegistry.SceneTextTertiary));
        theme.SetFont("font", Level, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("font_size", Level, LevelFontSize);
        SceneTextStyle.SetShadow(theme, context, Level);

        foreach (var className in new[] { Root, Branch, Advanced })
        {
            theme.SetTypeVariation(className, LabelType);
            theme.SetColor("font_color", className, context.Get(ThemeRegistry.SceneTextPrimary));
            theme.SetFont("font", className, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
            theme.SetFontSize("font_size", className, ClassFontSize);
            SceneTextStyle.SetShadow(theme, context, className);
        }
    }
}
