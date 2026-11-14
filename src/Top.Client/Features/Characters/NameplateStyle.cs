using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Characters;

public static class NameplateStyle
{
    public const int LevelCircleRadius = 11;

    public static readonly StringName Text = "NameplateText";

    public static readonly StringName GuildText = "GuildNameplateText";

    public static readonly StringName TeamGuildText = "TeamGuildNameplateText";

    public static readonly StringName ShipText = "ShipNameplateText";

    public static readonly StringName ShipOwnerText = "ShipOwnerNameplateText";

    public static readonly StringName ShipBar = "NameplateShipBar";

    public static readonly StringName BarGroup = "NameplateBarGroup";

    public static readonly StringName LevelCircle = "NameplateLevelCircle";

    public static readonly StringName LeaderMark = "NameplateLeaderMark";

    public static readonly StringName TeamName = "team";

    public static readonly StringName NpcName = "npc";

    public static readonly StringName EnemyName = "enemy";

    public static readonly StringName LevelHighestName = "level_highest";

    public static readonly StringName LevelHigherName = "level_higher";

    public static readonly StringName LevelHighName = "level_high";

    public static readonly StringName LevelLowName = "level_low";

    public static readonly StringName LevelLowerName = "level_lower";

    public static readonly StringName LevelLowestName = "level_lowest";

    public static readonly StringName AtlasName = "atlas";

    public static StringName? FindLevelColorName(LevelColor color)
    {
        return color switch
        {
            LevelColor.Highest => LevelHighestName,
            LevelColor.Higher => LevelHigherName,
            LevelColor.High => LevelHighName,
            LevelColor.Low => LevelLowName,
            LevelColor.Lower => LevelLowerName,
            LevelColor.Lowest => LevelLowestName,
            _ => null
        };
    }

    public static readonly StringName TrackName = "track";

    public static readonly StringName TrailName = "trail";

    public static readonly StringName EdgeName = "edge";

    public static readonly StringName HighName = "high";

    public static readonly StringName MiddleName = "middle";

    public static readonly StringName LowName = "low";

    public static readonly StringName ManaName = "mana";

    public static readonly StringName LevelName = "level";

    public static readonly StringName FillName = "fill";

    public static readonly StringName OutlineName = "outline";

    public static readonly StringName JewelName = "jewel";

    public static readonly StringName ShadowName = "shadow";

    private const int NameFontSize = 15;

    private const int GuildFontSize = 9;

    private const int TeamGuildFontSize = 10;

    private const int LevelFontSize = 10;

    private const int ShipFontSize = 9;

    private const int ShipOwnerFontSize = 14;

    private const int GuildGlyphSpacing = 1;

    private const int ShipGlyphSpacing = 2;

    private const int OutlineSize = 3;

    private const float EnemyHaloOpacity = 0.4f;

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        BuildTexts(theme, context);
        BuildBars(theme, context);

        theme.SetTypeVariation(LeaderMark, ControlType);
        theme.SetColor(FillName, LeaderMark, context.Get(ThemeRegistry.HudAccent));
        theme.SetColor(OutlineName, LeaderMark, context.Get(ThemeRegistry.HudFrameBackground));
        theme.SetColor(JewelName, LeaderMark, context.Get(ThemeRegistry.HealthLow));
        theme.SetColor(ShadowName, LeaderMark, context.Get(ThemeRegistry.WorldBarBorder));
    }

    private static void BuildTexts(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.HudText),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold), NameFontSize);
        theme.SetColor("font_outline_color", Text, context.Get(ThemeRegistry.WorldTextOutline));
        theme.SetConstant("outline_size", Text, OutlineSize);
        theme.SetColor(TeamName, Text, context.Get(ThemeRegistry.WorldTextTeam));
        theme.SetColor(NpcName, Text, context.Get(ThemeRegistry.WorldTextNpc));
        theme.SetColor(EnemyName, Text, context.Get(ThemeRegistry.WorldTextEnemy));
        theme.SetColor(LevelHighestName, Text, context.Get(ThemeRegistry.LevelHighest));
        theme.SetColor(LevelHigherName, Text, context.Get(ThemeRegistry.LevelHigher));
        theme.SetColor(LevelHighName, Text, context.Get(ThemeRegistry.LevelHigh));
        theme.SetColor(LevelLowName, Text, context.Get(ThemeRegistry.LevelLow));
        theme.SetColor(LevelLowerName, Text, context.Get(ThemeRegistry.LevelLower));
        theme.SetColor(LevelLowestName, Text, context.Get(ThemeRegistry.LevelLowest));

        LabelStyleFactory.AddVariant(theme, GuildText, Text, context.Get(ThemeRegistry.HudAccent),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, GuildGlyphSpacing), GuildFontSize);
        LabelStyleFactory.AddVariant(theme, TeamGuildText, GuildText,
            font: context.Get(ThemeRegistry.Body, FontWeight.SemiBold), fontSize: TeamGuildFontSize);
        LabelStyleFactory.AddVariant(theme, ShipOwnerText, Text, fontSize: ShipOwnerFontSize);
        LabelStyleFactory.AddVariant(theme, ShipText, Text, context.Get(ThemeRegistry.HudJobText),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, ShipGlyphSpacing), ShipFontSize);
    }

    private static void BuildBars(Theme theme, ThemeContext context)
    {
        var shadow = context.Get(ThemeRegistry.HudShadow);
        var disc = context.Get(ThemeRegistry.HudPortraitBackground);
        var enemy = context.Get(ThemeRegistry.WorldTextEnemy);
        var atlas = NameplateAtlas.Create(
            new NameplateAtlas.LevelCircleColors(shadow, context.Get(ThemeRegistry.HudPortraitHalo),
                context.Get(ThemeRegistry.HudPortraitBorder), disc),
            new NameplateAtlas.LevelCircleColors(shadow, context.Get(ThemeRegistry.HudPortraitHaloLeader),
                context.Get(ThemeRegistry.HudAccent), disc),
            new NameplateAtlas.LevelCircleColors(shadow, new Color(enemy, EnemyHaloOpacity), enemy, disc),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold), LevelFontSize);

        theme.SetTypeVariation(BarGroup, ControlType);
        theme.SetIcon(AtlasName, BarGroup, atlas);
        theme.SetColor(TrackName, BarGroup, context.Get(ThemeRegistry.HudBarTrack));
        theme.SetColor(TrailName, BarGroup, context.Get(ThemeRegistry.HudBarTrail));
        theme.SetColor(EdgeName, BarGroup, context.Get(ThemeRegistry.WorldBarBorder));
        theme.SetColor(HighName, BarGroup, context.Get(ThemeRegistry.HealthHigh));
        theme.SetColor(MiddleName, BarGroup, context.Get(ThemeRegistry.HealthMiddle));
        theme.SetColor(LowName, BarGroup, context.Get(ThemeRegistry.HealthLow));
        theme.SetColor(ManaName, BarGroup, context.Get(ThemeRegistry.Mana));

        theme.SetTypeVariation(ShipBar, ControlType);
        theme.SetColor(TrackName, ShipBar, context.Get(ThemeRegistry.WorldBarBackground));
        theme.SetColor(EdgeName, ShipBar, context.Get(ThemeRegistry.WorldBarBorder));
        theme.SetColor(HighName, ShipBar, context.Get(ThemeRegistry.HealthHigh));
        theme.SetColor(MiddleName, ShipBar, context.Get(ThemeRegistry.HealthMiddle));
        theme.SetColor(LowName, ShipBar, context.Get(ThemeRegistry.HealthLow));

        theme.SetTypeVariation(LevelCircle, ControlType);
        theme.SetIcon(AtlasName, LevelCircle, atlas);
        theme.SetColor(LevelName, LevelCircle, context.Get(ThemeRegistry.HudText));
    }
}
