using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class PressablePanelStyle
{
    public static readonly StringName PressablePanel = "PressablePanel";

    public static readonly StringName NormalName = "normal";

    public static readonly StringName HoverName = "hover";

    public static readonly StringName PressedName = "pressed";

    public static readonly StringName HoverPressedName = "hover_pressed";

    public static readonly StringName DisabledName = "disabled";

    public static readonly StringName FocusName = "focus";

    private static readonly StringName BaseButtonType = "BaseButton";

    public static void Build(Theme theme, ThemeContext context)
    {
        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(PressablePanel, BaseButtonType);
        theme.SetStylebox(NormalName, PressablePanel, empty);
        theme.SetStylebox(HoverName, PressablePanel, empty);
        theme.SetStylebox(PressedName, PressablePanel, empty);
        theme.SetStylebox(DisabledName, PressablePanel, empty);
        theme.SetStylebox(FocusName, PressablePanel, empty);
    }
}
