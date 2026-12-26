using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Combat;

public static class AttackSignStyle
{
    public static readonly StringName Type = "AttackSign";

    public static readonly StringName HarmfulRingName = "harmful_ring";

    public static readonly StringName HelpfulRingName = "helpful_ring";

    public static readonly StringName ResourceRingName = "resource_ring";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetColor(HarmfulRingName, Type, context.Get(ThemeRegistry.AttackSignRingHarmful));
        theme.SetColor(HelpfulRingName, Type, context.Get(ThemeRegistry.AttackSignRingHelpful));
        theme.SetColor(ResourceRingName, Type, context.Get(ThemeRegistry.AttackSignRingResource));
    }
}
