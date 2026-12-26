using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Skills;

public static class AreaMarkerStyle
{
    public static readonly StringName Type = "AreaMarker";

    public static readonly StringName HarmfulEdgeName = "harmful_edge";

    public static readonly StringName HarmfulFillName = "harmful_fill";

    public static readonly StringName HelpfulEdgeName = "helpful_edge";

    public static readonly StringName HelpfulFillName = "helpful_fill";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetColor(HarmfulEdgeName, Type, context.Get(ThemeRegistry.AreaMarkerEdgeHarmful));
        theme.SetColor(HarmfulFillName, Type, context.Get(ThemeRegistry.AreaMarkerFillHarmful));
        theme.SetColor(HelpfulEdgeName, Type, context.Get(ThemeRegistry.AreaMarkerEdgeHelpful));
        theme.SetColor(HelpfulFillName, Type, context.Get(ThemeRegistry.AreaMarkerFillHelpful));
    }
}
