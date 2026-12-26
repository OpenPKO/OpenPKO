using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Skills;

public static class SkillUpgradeButtonStyle
{
    public static readonly StringName Button = "SkillUpgradeButton";

    private const int FontSize = 19;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);
        var text = context.Get(ThemeRegistry.TextOnAccent);
        var rest = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.AccentNormal), radius);

        theme.SetTypeVariation(Button, ButtonType);
        theme.SetFont("font", Button, context.Get(ThemeRegistry.Caps, FontWeight.Bold));
        theme.SetFontSize("font_size", Button, FontSize);
        ButtonStates.SetTextColors(theme, Button, rest: text, hover: text, disabled: text);
        ButtonStates.SetBoxes(theme, Button,
            rest: rest,
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.AccentHover), radius),
            focus: new StyleBoxEmpty());
    }
}
