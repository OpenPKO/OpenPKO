using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hud;

public static class WindowBarStyle
{
    public static readonly StringName Button = "WindowBarButton";

    private const int FontSize = 22;

    private const int GlowSize = 6;

    private const int PressedIconDrop = 2;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ItemCellRadius);
        var borderWidth = context.Get(ThemeRegistry.BorderWidth);
        var accent = context.Get(ThemeRegistry.HudAccent);
        var rest = StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.HotbarSlotCellBackground),
            context.Get(ThemeRegistry.HotbarSlotCellBorder), borderWidth, radius);
        var hover = StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.HotbarSlotCellBackground), accent,
            borderWidth, radius);
        var pressed = StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.OverlayShade), accent, borderWidth,
            radius);

        hover.ShadowColor = context.Get(ThemeRegistry.WindowBarButtonGlowHover);
        hover.ShadowSize = GlowSize;
        pressed.ContentMarginTop = PressedIconDrop;

        theme.SetTypeVariation(Button, ButtonType);
        ButtonStates.SetBoxes(theme, Button, rest, hover, StyleBoxFactory.CreateEmpty());
        theme.SetStylebox("pressed", Button, pressed);
        theme.SetStylebox("hover_pressed", Button, pressed);
        ButtonStates.SetTextColors(theme, Button,
            rest: context.Get(ThemeRegistry.SceneTextPrimary),
            hover: accent,
            disabled: context.Get(ThemeRegistry.SceneTextDisabled));
        theme.SetFont("font", Button, IconStyle.Font);
        theme.SetFontSize("font_size", Button, FontSize);
    }
}
