using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hud;

public static class ZoneLineStyle
{
    public static readonly StringName Word = "ZoneLineWord";

    public static readonly StringName CityWord = "CityZoneLineWord";

    public static readonly StringName FieldWord = "FieldZoneLineWord";

    public static readonly StringName BannerWord = "BannerZoneLineWord";

    public static readonly StringName LevelUpBannerWord = "LevelUpBannerZoneLineWord";

    private const int WordFontSize = 14;

    private const int WordGlyphSpacing = 3;

    private const int BannerWordFontSize = 13;

    private const int BannerWordGlyphSpacing = 3;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Word, context.Get(ThemeRegistry.LoadingTextZone),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, WordGlyphSpacing), WordFontSize);
        LabelStyleFactory.AddVariant(theme, CityWord, Word, context.Get(ThemeRegistry.ZoneCity));
        LabelStyleFactory.AddVariant(theme, FieldWord, Word, context.Get(ThemeRegistry.ZoneField));

        LabelStyleFactory.AddVariant(theme, BannerWord, Word, context.Get(ThemeRegistry.SceneTextSecondary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium, BannerWordGlyphSpacing), BannerWordFontSize);
        SceneTextStyle.SetShadow(theme, context, BannerWord);
        LabelStyleFactory.AddVariant(theme, LevelUpBannerWord, BannerWord, context.Get(ThemeRegistry.Experience));
    }
}
