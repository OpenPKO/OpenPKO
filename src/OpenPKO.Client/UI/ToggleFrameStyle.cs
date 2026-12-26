using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class ToggleFrameStyle
{
    public static readonly StringName ToggleFrame = "ToggleFrame";

    public static readonly StringName CornerName = "corner";

    public static readonly StringName CornerShadowName = "corner_shadow";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(ToggleFrame, PanelType);
        theme.SetStylebox("panel", ToggleFrame, new StyleBoxEmpty());
        theme.SetColor(CornerName, ToggleFrame, context.Get(ThemeRegistry.ToggleFrameCorner));
        theme.SetColor(CornerShadowName, ToggleFrame, context.Get(ThemeRegistry.ToggleFrameCornerShadow));
    }
}
