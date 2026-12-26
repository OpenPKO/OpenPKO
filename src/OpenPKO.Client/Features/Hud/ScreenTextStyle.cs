using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Hud;

public static class ScreenTextStyle
{
    public static readonly StringName ScreenText = "ScreenText";

    private const int FontSize = 20;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, ScreenText, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Bold), FontSize);
        SceneTextStyle.SetShadow(theme, context, ScreenText);
    }
}
