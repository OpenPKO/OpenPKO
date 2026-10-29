using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Combat;

public static class MonsterInfoWindowStyle
{
    public static readonly StringName StatName = "MonsterInfoWindowStatName";

    public static readonly StringName StatValue = "MonsterInfoWindowStatValue";

    public static readonly StringName Chance = "MonsterInfoWindowChance";

    private const int StatFontSize = 13;

    private const int ChanceFontSize = 11;

    public static void Build(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.TextPrimary);
        var valueFont = context.Get(ThemeRegistry.Mono, FontWeight.SemiBold);

        LabelStyleFactory.Add(theme, StatName, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), StatFontSize);
        LabelStyleFactory.Add(theme, StatValue, text, valueFont, StatFontSize);
        LabelStyleFactory.Add(theme, Chance, text, valueFont, ChanceFontSize);
    }
}
