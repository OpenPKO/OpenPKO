using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI.Buttons;

public static class IconButtonStyle
{
    public static readonly StringName Button = "IconButton";

    private const int FontSize = 18;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);

        theme.SetTypeVariation(Button, ButtonType);
        ButtonStates.SetTextColors(theme, Button,
            rest: context.Get(ThemeRegistry.ControlIcon),
            hover: context.Get(ThemeRegistry.TextPrimary),
            disabled: context.Get(ThemeRegistry.TextDisabled));
        ButtonStates.SetBoxes(theme, Button,
            rest: StyleBoxFactory.CreateEmpty(),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover), radius),
            focus: FocusRing.Create(context, radius));
        theme.SetFont("font", Button, IconStyle.Font);
        theme.SetFontSize("font_size", Button, FontSize);
    }
}
