using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Skills;

public static class SkillRowStyle
{
    public static readonly StringName Row = "SkillRow";

    public static readonly StringName HoveredRow = "HoveredSkillRow";

    public static readonly StringName Name = "SkillRowName";

    public static readonly StringName DisabledName = "DisabledSkillRowName";

    public static readonly StringName Level = "SkillRowLevel";

    public static readonly StringName Max = "SkillRowMax";

    private const int LeftContentMargin = 4;

    private const int RightContentMargin = 6;

    private const int NameFontSize = 14;

    private const int LevelFontSize = 11;

    private const int MaxFontSize = 11;

    private const int MaxGlyphSpacing = 2;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var rest = StyleBoxFactory.CreateEmpty();
        var hovered = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ControlBackgroundHover),
            context.Get(ThemeRegistry.RowRadius));

        rest.ContentMarginLeft = LeftContentMargin;
        rest.ContentMarginRight = RightContentMargin;
        hovered.ContentMarginLeft = LeftContentMargin;
        hovered.ContentMarginRight = RightContentMargin;

        theme.SetTypeVariation(Row, PanelContainerType);
        theme.SetStylebox("panel", Row, rest);
        theme.SetTypeVariation(HoveredRow, Row);
        theme.SetStylebox("panel", HoveredRow, hovered);

        var nameFont = context.Get(ThemeRegistry.Body, FontWeight.SemiBold);

        LabelStyleFactory.Add(theme, Name, context.Get(ThemeRegistry.TextPrimary), nameFont, NameFontSize);
        LabelStyleFactory.AddVariant(theme, DisabledName, Name, context.Get(ThemeRegistry.TextTertiary));
        LabelStyleFactory.Add(theme, Level, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), LevelFontSize);
        LabelStyleFactory.Add(theme, Max, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, MaxGlyphSpacing), MaxFontSize);
    }
}
