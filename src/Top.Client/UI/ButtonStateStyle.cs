using Godot;

namespace Top.Client.UI;

public static class ButtonStateStyle
{
    private static readonly string[] HoverColorNames =
        ["font_hover_color", "font_hover_pressed_color", "font_pressed_color"];

    public static void SetTextColors(
        Theme theme,
        StringName type,
        Color rest,
        Color hover,
        Color disabled,
        Color? focus = null)
    {
        SetRestTextColor(theme, type, rest, focus);
        SetHoverTextColor(theme, type, hover);

        theme.SetColor("font_disabled_color", type, disabled);
    }

    public static void SetRestTextColor(Theme theme, StringName type, Color rest, Color? focus = null)
    {
        theme.SetColor("font_color", type, rest);
        theme.SetColor("font_focus_color", type, focus ?? rest);
    }

    public static void SetHoverTextColor(Theme theme, StringName type, Color hover)
    {
        foreach (var name in HoverColorNames)
        {
            theme.SetColor(name, type, hover);
        }
    }

    public static void SetBoxes(Theme theme, StringName type, StyleBox rest, StyleBox hover, StyleBox focus)
    {
        theme.SetStylebox("normal", type, rest);
        theme.SetStylebox("disabled", type, rest);
        theme.SetStylebox("hover", type, hover);
        theme.SetStylebox("pressed", type, hover);
        theme.SetStylebox("focus", type, focus);
    }

    public static void SetHoverBox(Theme theme, StringName type, StyleBox hover)
    {
        theme.SetStylebox("hover", type, hover);
        theme.SetStylebox("pressed", type, hover);
    }
}
