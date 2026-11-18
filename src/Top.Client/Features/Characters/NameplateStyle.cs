using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Characters;

public static class NameplateStyle
{
    public static readonly StringName Text = "NameplateText";

    public static readonly StringName GuildText = "GuildNameplateText";

    public static readonly StringName ShipGuildText = "ShipGuildNameplateText";

    public static readonly StringName ShipText = "ShipNameplateText";

    public static readonly StringName ShipOwnerText = "ShipOwnerNameplateText";

    public static readonly StringName ShipBar = "NameplateShipBar";

    public static readonly StringName BarGroup = "NameplateBarGroup";

    public static readonly StringName LevelCell = "NameplateLevelCell";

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

    public static readonly StringName ResourceName = "resource";

    public static readonly StringName LevelName = "level";

    public static readonly StringName BackgroundName = "background";

    public static readonly StringName FillName = "fill";

    public static readonly StringName OutlineName = "outline";

    private const int NameFontSize = 14;

    private const int GuildFontSize = 10;

    private const int ShipGuildFontSize = 9;

    private const int LevelFontSize = 10;

    private const int ShipFontSize = 9;

    private const int ShipOwnerFontSize = 14;

    private const int ShipGuildGlyphSpacing = 1;

    private const int ShipGlyphSpacing = 2;

    private const int OutlineSize = 4;

    private const int ShipOutlineSize = 3;

    private static readonly StringName ControlType = "Control";

    private static readonly StringName OutlineSizeName = "outline_size";

    public static void Build(Theme theme, ThemeContext context)
    {
        BuildTexts(theme, context);
        BuildBars(theme, context);

        theme.SetTypeVariation(LeaderMark, ControlType);
        theme.SetColor(FillName, LeaderMark, context.Get(ThemeRegistry.HudAccent));
        theme.SetColor(OutlineName, LeaderMark, context.Get(ThemeRegistry.WorldTextOutline));
    }

    private static void BuildTexts(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.HudText),
            context.Get(ThemeRegistry.Body, FontWeight.Bold), NameFontSize);
        theme.SetColor("font_outline_color", Text, context.Get(ThemeRegistry.WorldTextOutline));
        theme.SetConstant(OutlineSizeName, Text, OutlineSize);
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
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), GuildFontSize);
        LabelStyleFactory.AddVariant(theme, ShipGuildText, GuildText,
            font: context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, ShipGuildGlyphSpacing),
            fontSize: ShipGuildFontSize);
        LabelStyleFactory.AddVariant(theme, ShipOwnerText, Text,
            font: context.Get(ThemeRegistry.Caps, FontWeight.Bold), fontSize: ShipOwnerFontSize);
        LabelStyleFactory.AddVariant(theme, ShipText, Text, context.Get(ThemeRegistry.HudJobText),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, ShipGlyphSpacing), ShipFontSize);

        foreach (var shipText in new[] { ShipGuildText, ShipOwnerText, ShipText })
        {
            theme.SetConstant(OutlineSizeName, shipText, ShipOutlineSize);
        }
    }

    private static void BuildBars(Theme theme, ThemeContext context)
    {
        var atlas = NameplateAtlas.Create(context.Get(ThemeRegistry.Body, FontWeight.Bold), LevelFontSize);

        theme.SetTypeVariation(BarGroup, ControlType);
        theme.SetIcon(AtlasName, BarGroup, atlas);
        theme.SetColor(TrackName, BarGroup, context.Get(ThemeRegistry.HudBarTrack));
        theme.SetColor(TrailName, BarGroup, context.Get(ThemeRegistry.HudBarTrail));
        theme.SetColor(EdgeName, BarGroup, context.Get(ThemeRegistry.WorldTextOutline));
        theme.SetColor(HighName, BarGroup, context.Get(ThemeRegistry.HealthHigh));
        theme.SetColor(MiddleName, BarGroup, context.Get(ThemeRegistry.HealthMiddle));
        theme.SetColor(LowName, BarGroup, context.Get(ThemeRegistry.HealthLow));
        theme.SetColor(ManaName, BarGroup, context.Get(ThemeRegistry.Mana));
        theme.SetColor(ResourceName, BarGroup, context.Get(ThemeRegistry.WorldResource));

        theme.SetTypeVariation(ShipBar, ControlType);
        theme.SetColor(TrackName, ShipBar, context.Get(ThemeRegistry.WorldBarBackground));
        theme.SetColor(EdgeName, ShipBar, context.Get(ThemeRegistry.WorldBarBorder));
        theme.SetColor(HighName, ShipBar, context.Get(ThemeRegistry.HealthHigh));
        theme.SetColor(MiddleName, ShipBar, context.Get(ThemeRegistry.HealthMiddle));
        theme.SetColor(LowName, ShipBar, context.Get(ThemeRegistry.HealthLow));

        theme.SetTypeVariation(LevelCell, ControlType);
        theme.SetIcon(AtlasName, LevelCell, atlas);
        theme.SetColor(BackgroundName, LevelCell, context.Get(ThemeRegistry.HudPortraitBackground));
        theme.SetColor(LevelName, LevelCell, context.Get(ThemeRegistry.HudText));
    }
}
