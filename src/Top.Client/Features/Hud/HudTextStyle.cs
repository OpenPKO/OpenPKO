using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Hud;

public static class HudTextStyle
{
    public static readonly StringName World = "HudWorldText";

    public static readonly StringName PlayerName = "HudPlayerName";

    public static readonly StringName PlayerNameDead = "HudPlayerNameDead";

    public static readonly StringName PlayerJob = "HudPlayerJob";

    public static readonly StringName PlayerHealth = "HudPlayerHealth";

    public static readonly StringName PlayerMaxHealth = "HudPlayerMaxHealth";

    public static readonly StringName PlayerDead = "HudPlayerDead";

    public static readonly StringName PartyName = "HudPartyName";

    public static readonly StringName PartyNameDead = "HudPartyNameDead";

    public static readonly StringName PartyLevel = "HudPartyLevel";

    public static readonly StringName PartyHealth = "HudPartyHealth";

    public static readonly StringName PartyDead = "HudPartyDead";

    public static readonly StringName BoatName = "HudBoatName";

    public static readonly StringName BoatVitals = "HudBoatVitals";

    public static readonly StringName BoatVitalsKey = "HudBoatVitalsKey";

    public static readonly StringName ExperienceLabel = "HudExperienceLabel";

    public static readonly StringName Level = "HudLevel";

    public static readonly StringName FairyLevel = "HudFairyLevel";

    private const int ShadowOffsetX = 0;

    private const int ShadowOffsetY = 1;

    private const int ShadowOutlineSize = 2;

    private const int PlayerNameFontSize = 23;

    private const int PlayerHealthFontSize = 17;

    private const int PlayerJobFontSize = 11;

    private const int PartyNameFontSize = 15;

    private const int SmallFontSize = 10;

    private const int LevelFontSize = 14;

    private const int JobGlyphSpacing = 2;

    private const int PlayerDeadGlyphSpacing = 2;

    private const int PartyDeadGlyphSpacing = 1;

    private const int BoatVitalsKeyFontSize = 13;

    private const int BoatVitalsKeyGlyphSpacing = 1;

    private static readonly StringName LabelType = "Label";

    public static StringName NameOf(HudFrameKind kind, bool isDead)
    {
        return (kind, isDead) switch
        {
            (HudFrameKind.Player, false) => PlayerName,
            (HudFrameKind.Player, true) => PlayerNameDead,
            (_, false) => PartyName,
            _ => PartyNameDead
        };
    }

    public static void Build(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.HudText);
        var dead = context.Get(ThemeRegistry.HudTextDead);
        var capsBold = context.Get(ThemeRegistry.Caps, FontWeight.Bold);
        var monoMedium = context.Get(ThemeRegistry.Mono, FontWeight.Medium);
        var low = context.Get(ThemeRegistry.HealthLow);

        theme.SetTypeVariation(World, LabelType);
        theme.SetColor("font_color", World, text);
        theme.SetColor("font_shadow_color", World, context.Get(ThemeRegistry.HudTextShadow));
        theme.SetConstant("shadow_offset_x", World, ShadowOffsetX);
        theme.SetConstant("shadow_offset_y", World, ShadowOffsetY);
        theme.SetConstant("shadow_outline_size", World, ShadowOutlineSize);

        LabelStyleFactory.AddVariant(theme, PlayerName, World, font: capsBold, fontSize: PlayerNameFontSize);
        LabelStyleFactory.AddVariant(theme, PlayerNameDead, PlayerName, color: dead);
        LabelStyleFactory.AddVariant(theme, PlayerJob, World, context.Get(ThemeRegistry.HudJobText),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, JobGlyphSpacing), PlayerJobFontSize);
        LabelStyleFactory.AddVariant(theme, PlayerHealth, World, font: capsBold, fontSize: PlayerHealthFontSize);
        LabelStyleFactory.AddVariant(theme, PlayerMaxHealth, World, context.Get(ThemeRegistry.HudVitalsTextMaximum),
            monoMedium, PlayerJobFontSize);
        LabelStyleFactory.AddVariant(theme, PlayerDead, World, low,
            context.Get(ThemeRegistry.Mono, FontWeight.Bold, PlayerDeadGlyphSpacing), PlayerHealthFontSize);

        LabelStyleFactory.AddVariant(theme, PartyName, World, font: capsBold, fontSize: PartyNameFontSize);
        LabelStyleFactory.AddVariant(theme, PartyNameDead, PartyName, color: dead);
        LabelStyleFactory.AddVariant(theme, PartyLevel, World, context.Get(ThemeRegistry.HudLevelText), monoMedium,
            SmallFontSize);
        LabelStyleFactory.AddVariant(theme, PartyHealth, World, context.Get(ThemeRegistry.HudVitalsText), monoMedium,
            SmallFontSize);
        LabelStyleFactory.AddVariant(theme, PartyDead, World, low,
            context.Get(ThemeRegistry.Mono, FontWeight.Bold, PartyDeadGlyphSpacing), SmallFontSize);

        LabelStyleFactory.AddVariant(theme, BoatName, World, font: capsBold, fontSize: PartyNameFontSize);
        LabelStyleFactory.AddVariant(theme, BoatVitals, World, context.Get(ThemeRegistry.HudVitalsTextMaximum),
            monoMedium, PlayerJobFontSize);
        LabelStyleFactory.AddVariant(theme, BoatVitalsKey, World, context.Get(ThemeRegistry.HudTipKeyText),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, BoatVitalsKeyGlyphSpacing), BoatVitalsKeyFontSize);

        LabelStyleFactory.AddVariant(theme, ExperienceLabel, World, context.Get(ThemeRegistry.Experience),
            context.Get(ThemeRegistry.Mono, FontWeight.Bold), SmallFontSize);
        LabelStyleFactory.AddVariant(theme, FairyLevel, World, context.Get(ThemeRegistry.HudLevelText), monoMedium,
            SmallFontSize);

        LabelStyleFactory.Add(theme, Level, text, capsBold, LevelFontSize);
    }
}
