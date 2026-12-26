using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hud;

public static class HudTextStyle
{
    public static readonly StringName World = "HudWorldText";

    public static readonly StringName PlayerName = "HudPlayerName";

    public static readonly StringName PlayerNameDead = "HudPlayerNameDead";

    public static readonly StringName PlayerJob = "HudPlayerJob";

    public static readonly StringName PlayerHp = "HudPlayerHp";

    public static readonly StringName PlayerMaxHp = "HudPlayerMaxHp";

    public static readonly StringName PlayerDead = "HudPlayerDead";

    public static readonly StringName PartyName = "HudPartyName";

    public static readonly StringName PartyNameDead = "HudPartyNameDead";

    public static readonly StringName PartyLevel = "HudPartyLevel";

    public static readonly StringName PartyHp = "HudPartyHp";

    public static readonly StringName PartyDead = "HudPartyDead";

    public static readonly StringName ShipName = "HudShipName";

    public static readonly StringName ShipVitals = "HudShipVitals";

    public static readonly StringName ShipVitalsKey = "HudShipVitalsKey";

    public static readonly StringName FollowLabel = "HudFollowLabel";

    public static readonly StringName ExperienceLabel = "HudExperienceLabel";

    public static readonly StringName Level = "HudLevel";

    public static readonly StringName FairyLevel = "HudFairyLevel";

    private const int ShadowOffsetX = 0;

    private const int ShadowOffsetY = 1;

    private const int ShadowOutlineSize = 2;

    private const int PlayerNameFontSize = 23;

    private const int PlayerHpFontSize = 17;

    private const int PlayerJobFontSize = 11;

    private const int PartyNameFontSize = 15;

    private const int SmallFontSize = 10;

    private const int LevelFontSize = 14;

    private const int JobGlyphSpacing = 2;

    private const int PlayerDeadGlyphSpacing = 2;

    private const int PartyDeadGlyphSpacing = 1;

    private const int ShipVitalsKeyFontSize = 13;

    private const int ShipVitalsKeyGlyphSpacing = 1;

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
        var low = context.Get(ThemeRegistry.HpLow);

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
        LabelStyleFactory.AddVariant(theme, PlayerHp, World, font: capsBold, fontSize: PlayerHpFontSize);
        LabelStyleFactory.AddVariant(theme, PlayerMaxHp, World, context.Get(ThemeRegistry.HudVitalsTextMaximum),
            monoMedium, PlayerJobFontSize);
        LabelStyleFactory.AddVariant(theme, PlayerDead, World, low,
            context.Get(ThemeRegistry.Mono, FontWeight.Bold, PlayerDeadGlyphSpacing), PlayerHpFontSize);

        LabelStyleFactory.AddVariant(theme, PartyName, World, font: capsBold, fontSize: PartyNameFontSize);
        LabelStyleFactory.AddVariant(theme, PartyNameDead, PartyName, color: dead);
        LabelStyleFactory.AddVariant(theme, PartyLevel, World, context.Get(ThemeRegistry.HudLevelText), monoMedium,
            SmallFontSize);
        LabelStyleFactory.AddVariant(theme, PartyHp, World, context.Get(ThemeRegistry.HudVitalsText), monoMedium,
            SmallFontSize);
        LabelStyleFactory.AddVariant(theme, PartyDead, World, low,
            context.Get(ThemeRegistry.Mono, FontWeight.Bold, PartyDeadGlyphSpacing), SmallFontSize);

        LabelStyleFactory.AddVariant(theme, ShipName, World, font: capsBold, fontSize: PartyNameFontSize);
        LabelStyleFactory.AddVariant(theme, ShipVitals, World, context.Get(ThemeRegistry.HudVitalsTextMaximum),
            monoMedium, PlayerJobFontSize);
        LabelStyleFactory.AddVariant(theme, ShipVitalsKey, World, context.Get(ThemeRegistry.HudTipKeyText),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, ShipVitalsKeyGlyphSpacing), ShipVitalsKeyFontSize);

        LabelStyleFactory.AddVariant(theme, FollowLabel, World, font: capsBold, fontSize: PartyNameFontSize);

        LabelStyleFactory.AddVariant(theme, ExperienceLabel, World, context.Get(ThemeRegistry.Experience),
            context.Get(ThemeRegistry.Mono, FontWeight.Bold), SmallFontSize);
        LabelStyleFactory.AddVariant(theme, FairyLevel, World, context.Get(ThemeRegistry.HudLevelText), monoMedium,
            SmallFontSize);

        LabelStyleFactory.Add(theme, Level, text, capsBold, LevelFontSize);
    }
}
