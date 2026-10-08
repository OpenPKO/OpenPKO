using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI.Buttons;

public static class IconCaptionButtonStyle
{
    public static readonly StringName Button = "IconCaptionButton";

    public static readonly StringName ToggledButton = "ToggledIconCaptionButton";

    public static readonly StringName Icon = "IconCaptionButtonIcon";

    private const int FontSize = 13;

    private const int IconFontSize = 16;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = (int)context.Get(ThemeRegistry.ControlRadius);
        var accent = context.Get(ThemeRegistry.AccentNormal);
        var toggledBox = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundToggled), radius);

        theme.SetTypeVariation(Button, ButtonType);
        ButtonStateStyle.SetTextColors(theme, Button,
            rest: context.Get(ThemeRegistry.TextSecondary),
            hover: context.Get(ThemeRegistry.TextPrimary),
            disabled: context.Get(ThemeRegistry.TextDisabled));
        ButtonStateStyle.SetBoxes(theme, Button,
            rest: StyleBoxFactory.CreateEmpty(),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover), radius),
            focus: FocusStyle.Create(context, radius));
        theme.SetFont("font", Button, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Button, FontSize);

        theme.SetTypeVariation(ToggledButton, Button);
        ButtonStateStyle.SetRestTextColor(theme, ToggledButton, accent);
        ButtonStateStyle.SetHoverTextColor(theme, ToggledButton, accent);
        theme.SetStylebox("normal", ToggledButton, toggledBox);
        ButtonStateStyle.SetHoverBox(theme, ToggledButton, toggledBox);

        theme.SetTypeVariation(Icon, IconStyle.Icon);
        theme.SetFontSize("font_size", Icon, IconFontSize);
    }
}
