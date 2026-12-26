using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.MainMenu.Servers.Widgets;

public static class ServerLineStyle
{
    public static readonly StringName Text = "ServerLineText";

    public static readonly StringName NameText = "NameServerLineText";

    public static readonly StringName DetailText = "DetailServerLineText";

    public static readonly StringName Mark = "ServerLineMark";

    private const int FontSize = 15;

    private const int GlyphSpacing = 2;

    private static readonly StringName LabelType = "Label";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Text, LabelType);
        theme.SetColor("font_color", Text, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", Text, context.Get(ThemeRegistry.Mono, FontWeight.SemiBold, GlyphSpacing));
        theme.SetFontSize("font_size", Text, FontSize);
        SceneTextStyle.SetSmallShadow(theme, context, Text);

        theme.SetTypeVariation(NameText, Text);
        theme.SetColor("font_color", NameText, context.Get(ThemeRegistry.SceneServerLineText));

        theme.SetTypeVariation(DetailText, Text);
        theme.SetColor("font_color", DetailText, context.Get(ThemeRegistry.SceneTextTertiary));

        theme.SetTypeVariation(Mark, PanelType);
        theme.SetStylebox("panel", Mark,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.AccentNormal), StyleBoxFactory.SquareCorner));
    }
}
