using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Characters;

public static class NameplateStyle
{
    public static readonly StringName Text = "NameplateText";

    public static readonly StringName GuildText = "GuildNameplateText";

    public static readonly StringName Bar = "NameplateBar";

    public static readonly StringName HighName = "high";

    public static readonly StringName MiddleName = "middle";

    public static readonly StringName LowName = "low";

    private const int FontSize = 18;

    private const int OutlineSize = 4;

    private static readonly StringName LabelType = "Label";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Text, LabelType);
        theme.SetColor("font_color", Text, context.Get(ThemeRegistry.WorldText));
        theme.SetColor("font_outline_color", Text, context.Get(ThemeRegistry.WorldTextOutline));
        theme.SetConstant("outline_size", Text, OutlineSize);
        theme.SetFont("font", Text, context.Get(ThemeRegistry.World, FontWeight.Regular));
        theme.SetFontSize("font_size", Text, FontSize);

        theme.SetTypeVariation(GuildText, Text);
        theme.SetColor("font_color", GuildText, context.Get(ThemeRegistry.WorldTextGuild));

        var bar = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.WorldBarBackground), StyleBoxFactory.SquareCorner);

        bar.AntiAliasing = false;

        theme.SetTypeVariation(Bar, PanelType);
        theme.SetStylebox("panel", Bar, bar);
        theme.SetColor(HighName, Bar, context.Get(ThemeRegistry.HealthHigh));
        theme.SetColor(MiddleName, Bar, context.Get(ThemeRegistry.HealthMiddle));
        theme.SetColor(LowName, Bar, context.Get(ThemeRegistry.HealthLow));
    }
}
