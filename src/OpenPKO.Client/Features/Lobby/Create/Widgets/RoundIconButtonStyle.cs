using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public static class RoundIconButtonStyle
{
    public static readonly StringName Button = "RoundIconButton";

    public static readonly StringName SmallButton = "SmallRoundIconButton";

    private const int IconSize = 28;

    private const int SmallIconSize = 22;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var borderWidth = context.Get(ThemeRegistry.BorderWidth);
        var hoverFill = context.Get(ThemeRegistry.SceneControlBackgroundHover);
        var edge = context.Get(ThemeRegistry.SceneRoundButtonBorder);

        theme.SetTypeVariation(Button, ButtonType);
        SetBoxes(theme, Button, CreateCircle(Colors.Transparent, edge, borderWidth),
            CreateCircle(hoverFill, edge, borderWidth));
        ButtonStates.SetTextColors(theme, Button,
            rest: context.Get(ThemeRegistry.SceneTextPrimary),
            hover: context.Get(ThemeRegistry.SceneTextPrimary),
            disabled: context.Get(ThemeRegistry.SceneTextDisabled));
        theme.SetFont("font", Button, IconStyle.Font);
        theme.SetFontSize("font_size", Button, IconSize);
        SceneTextStyle.SetSmallShadow(theme, context, Button);

        theme.SetTypeVariation(SmallButton, Button);
        SetBoxes(theme, SmallButton, CreateCircle(Colors.Transparent, Colors.Transparent, 0),
            CreateCircle(hoverFill, Colors.Transparent, 0));
        ButtonStates.SetTextColors(theme, SmallButton,
            rest: context.Get(ThemeRegistry.SceneTextSecondary),
            hover: context.Get(ThemeRegistry.SceneTextPrimary),
            disabled: context.Get(ThemeRegistry.SceneTextDisabled),
            focus: context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFontSize("font_size", SmallButton, SmallIconSize);
    }

    private static void SetBoxes(Theme theme, StringName type, StyleBox rest, StyleBox lit)
    {
        ButtonStates.SetBoxes(theme, type, rest: rest, hover: lit, focus: lit);
    }

    private static CircleStyleBox CreateCircle(Color fill, Color edge, int edgeWidth)
    {
        return new CircleStyleBox { Fill = fill, Edge = edge, EdgeWidth = edgeWidth };
    }
}
