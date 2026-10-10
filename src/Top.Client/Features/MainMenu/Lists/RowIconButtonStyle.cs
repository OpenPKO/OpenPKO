using Godot;
using Top.Client.UI.Theming;
using Top.Client.UI;

namespace Top.Client.Features.MainMenu.Lists;

public static class RowIconButtonStyle
{
    public static readonly StringName Button = "RowIconButton";

    public static readonly StringName DestructiveButton = "DestructiveRowIconButton";

    private const int FontSize = 21;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.RowButtonRadius);

        theme.SetTypeVariation(Button, ButtonType);

        ButtonStateStyle.SetTextColors(theme, Button,
            rest: context.Get(ThemeRegistry.SceneTextTertiary),
            hover: context.Get(ThemeRegistry.SceneTextPrimary),
            disabled: context.Get(ThemeRegistry.SceneTextDisabled));
        ButtonStateStyle.SetBoxes(theme, Button,
            rest: StyleBoxFactory.CreateEmpty(),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.SceneControlBackgroundHover), radius),
            focus: FocusStyle.CreateForScene(context, radius));

        theme.SetFont("font", Button, IconStyle.Font);
        theme.SetFontSize("font_size", Button, FontSize);

        theme.SetTypeVariation(DestructiveButton, Button);
        ButtonStateStyle.SetHoverTextColor(theme, DestructiveButton, context.Get(ThemeRegistry.SceneDestructiveText));
        ButtonStateStyle.SetHoverBox(theme, DestructiveButton,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.SceneControlDestructiveBackgroundHover), radius));
    }
}
