using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Characters.Movement;

public static class FollowRingStyle
{
    public static readonly StringName Type = "FollowRing";

    public static readonly StringName EdgeName = "edge";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetColor(EdgeName, Type, context.Get(ThemeRegistry.FollowRingEdge));
    }
}
