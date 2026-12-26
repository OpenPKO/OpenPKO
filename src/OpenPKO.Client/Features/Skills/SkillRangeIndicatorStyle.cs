using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Skills;

public static class SkillRangeIndicatorStyle
{
    public static readonly StringName Type = "SkillRangeIndicator";

    public static readonly StringName EdgeName = "edge";

    public static readonly StringName FillName = "fill";

    public static readonly StringName WalkLineName = "walk_line";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetColor(EdgeName, Type, context.Get(ThemeRegistry.SkillRangeIndicatorEdge));
        theme.SetColor(FillName, Type, context.Get(ThemeRegistry.SkillRangeIndicatorFill));
        theme.SetColor(WalkLineName, Type, context.Get(ThemeRegistry.SkillRangeIndicatorWalkLine));
    }
}
