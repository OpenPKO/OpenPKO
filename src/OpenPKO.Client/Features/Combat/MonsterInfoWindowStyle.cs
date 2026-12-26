using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Combat;

public static class MonsterInfoWindowStyle
{
    public static readonly StringName StatName = "MonsterInfoWindowStatName";

    public static readonly StringName StatValue = "MonsterInfoWindowStatValue";

    public static readonly StringName LootCheckBox = "MonsterInfoWindowLootCheckBox";

    private const int StatFontSize = 13;

    private const int ChanceFontSize = 11;

    private const int CheckSeparation = Spacing.Space4;

    private static readonly StringName CheckBoxType = "CheckBox";

    public static void Build(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.TextPrimary);
        var valueFont = context.Get(ThemeRegistry.Mono, FontWeight.SemiBold);

        LabelStyleFactory.Add(theme, StatName, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), StatFontSize);
        LabelStyleFactory.Add(theme, StatValue, text, valueFont, StatFontSize);

        BuildLootCheckBox(theme, context, text, valueFont);
    }

    private static void BuildLootCheckBox(Theme theme, ThemeContext context, Color text, Font font)
    {
        var filteredText = context.Get(ThemeRegistry.TextTertiary);

        theme.SetTypeVariation(LootCheckBox, CheckBoxType);
        theme.SetFont("font", LootCheckBox, font);
        theme.SetFontSize("font_size", LootCheckBox, ChanceFontSize);
        theme.SetConstant("h_separation", LootCheckBox, CheckSeparation);
        theme.SetColor("font_color", LootCheckBox, filteredText);
        theme.SetColor("font_focus_color", LootCheckBox, filteredText);
        theme.SetColor("font_hover_color", LootCheckBox, filteredText);
        theme.SetColor("font_pressed_color", LootCheckBox, text);
        theme.SetColor("font_hover_pressed_color", LootCheckBox, text);
    }
}
