using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Characters.Info;

public static class CharacterInfoStyle
{
    public static readonly StringName LineKey = "CharacterInfoLineKey";

    public static readonly StringName LineValue = "CharacterInfoLineValue";

    public static readonly StringName NameLineValue = "NameCharacterInfoLineValue";

    public static readonly StringName EmptyLineValue = "EmptyCharacterInfoLineValue";

    public static readonly StringName ExperienceLineValue = "ExperienceCharacterInfoLineValue";

    public static readonly StringName HealthLineValue = "HealthCharacterInfoLineValue";

    public static readonly StringName ManaLineValue = "ManaCharacterInfoLineValue";

    public static readonly StringName BaseStatName = "CharacterInfoBaseStatName";

    public static readonly StringName BaseStatTotal = "CharacterInfoBaseStatTotal";

    public static readonly StringName StatBase = "CharacterInfoStatBase";

    public static readonly StringName StatBonus = "CharacterInfoStatBonus";

    public static readonly StringName NegativeStatBonus = "NegativeCharacterInfoStatBonus";

    public static readonly StringName StatTotal = "CharacterInfoStatTotal";

    public static readonly StringName SpendPointButton = "CharacterInfoSpendPointButton";

    private const int KeyFontSize = 13;

    private const int ValueFontSize = 15;

    private const int NameFontSize = 17;

    private const int BaseStatNameFontSize = 15;

    private const int BaseStatNameGlyphSpacing = 1;

    private const int BaseStatTotalFontSize = 16;

    private const int StatPartFontSize = 14;

    private const int StatTotalFontSize = 15;

    private const int SpendPointFontSize = 22;
    private const int SpendPointLineTrim = -3;

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var bold = context.Get(ThemeRegistry.Caps, FontWeight.Bold);
        var semiBold = context.Get(ThemeRegistry.Caps, FontWeight.SemiBold);
        var primary = context.Get(ThemeRegistry.TextPrimary);
        var secondary = context.Get(ThemeRegistry.TextSecondary);

        LabelStyleFactory.Add(theme, LineKey, secondary, context.Get(ThemeRegistry.Body, FontWeight.Medium),
            KeyFontSize);
        LabelStyleFactory.Add(theme, LineValue, primary, bold, ValueFontSize);
        LabelStyleFactory.AddVariant(theme, NameLineValue, LineValue, fontSize: NameFontSize);
        LabelStyleFactory.AddVariant(theme, EmptyLineValue, LineValue, context.Get(ThemeRegistry.TextTertiary));
        LabelStyleFactory.AddVariant(theme, ExperienceLineValue, LineValue, context.Get(ThemeRegistry.Experience));
        LabelStyleFactory.AddVariant(theme, HealthLineValue, LineValue, context.Get(ThemeRegistry.HealthHigh));
        LabelStyleFactory.AddVariant(theme, ManaLineValue, LineValue, context.Get(ThemeRegistry.Mana));

        LabelStyleFactory.Add(theme, BaseStatName, secondary,
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, BaseStatNameGlyphSpacing), BaseStatNameFontSize);
        LabelStyleFactory.Add(theme, BaseStatTotal, primary, bold, BaseStatTotalFontSize);
        LabelStyleFactory.Add(theme, StatBase, context.Get(ThemeRegistry.TextTertiary), semiBold, StatPartFontSize);
        LabelStyleFactory.Add(theme, StatBonus, context.Get(ThemeRegistry.ItemTooltipTextBonus), semiBold,
            StatPartFontSize);
        LabelStyleFactory.AddVariant(theme, NegativeStatBonus, StatBonus, context.Get(ThemeRegistry.StatusError));
        LabelStyleFactory.Add(theme, StatTotal, primary, bold, StatTotalFontSize);

        var noBox = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(SpendPointButton, ButtonType);
        ButtonStates.SetTextColors(theme, SpendPointButton, rest: context.Get(ThemeRegistry.AccentNormal),
            hover: context.Get(ThemeRegistry.AccentHover), disabled: context.Get(ThemeRegistry.TextDisabled));
        ButtonStates.SetBoxes(theme, SpendPointButton, rest: noBox, hover: noBox, focus: noBox);
        theme.SetFont("font", SpendPointButton, new FontVariation
        {
            BaseFont = IconStyle.Font,
            SpacingTop = SpendPointLineTrim,
            SpacingBottom = SpendPointLineTrim,
        });
        theme.SetFontSize("font_size", SpendPointButton, SpendPointFontSize);
    }
}
