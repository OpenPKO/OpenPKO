using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Create;

public static class CharacterCreationStyle
{
    public static readonly StringName Dim = "CreationDim";

    public static readonly StringName MenuScrim = "CreationMenuScrim";

    public static readonly StringName ModelPanel = "CreationModelPanel";

    public static readonly StringName StartQuestion = "StartQuestion";

    public static readonly StringName TurnInfo = "TurnInfo";

    public static readonly StringName TurnInfoDetail = "TurnInfoDetail";

    public static readonly StringName NameColorName = "name_color";

    private const int QuestionFontSize = 18;

    private const int TurnInfoFontSize = 18;

    private const int TurnInfoGlyphSpacing = 3;

    private const int TurnInfoDetailFontSize = 14;

    private const float ScrimMiddleOffset = 0.55f;

    private const float ScrimMiddleAlpha = 0.55f;

    private const float ScrimEdgeAlpha = 0.8f;

    private const int ScrimGradientWidth = 256;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName LabelType = "Label";

    private static readonly StringName RichTextLabelType = "RichTextLabel";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Dim, PanelType);
        theme.SetStylebox("panel", Dim,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.Scrim), StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(MenuScrim, PanelType);
        theme.SetStylebox("panel", MenuScrim, CreateMenuScrim(context.Get(ThemeRegistry.OverlayShade)));

        theme.SetTypeVariation(ModelPanel, PanelType);
        theme.SetStylebox("panel", ModelPanel, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.SceneRowBackground),
            context.Get(ThemeRegistry.SceneRowBorder),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.RowRadius)));

        theme.SetTypeVariation(StartQuestion, RichTextLabelType);
        theme.SetColor("default_color", StartQuestion, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetColor(NameColorName, StartQuestion, context.Get(ThemeRegistry.SceneAccentText));
        theme.SetFont("normal_font", StartQuestion, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFont("bold_font", StartQuestion, context.Get(ThemeRegistry.Body, FontWeight.Bold));
        theme.SetFontSize("normal_font_size", StartQuestion, QuestionFontSize);
        theme.SetFontSize("bold_font_size", StartQuestion, QuestionFontSize);
        SceneTextStyle.SetShadow(theme, context, StartQuestion);

        theme.SetTypeVariation(TurnInfo, LabelType);
        theme.SetColor("font_color", TurnInfo, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", TurnInfo, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, TurnInfoGlyphSpacing));
        theme.SetFontSize("font_size", TurnInfo, TurnInfoFontSize);
        SceneTextStyle.SetShadow(theme, context, TurnInfo);

        theme.SetTypeVariation(TurnInfoDetail, LabelType);
        theme.SetColor("font_color", TurnInfoDetail, context.Get(ThemeRegistry.SceneTextSecondary));
        theme.SetFont("font", TurnInfoDetail, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("font_size", TurnInfoDetail, TurnInfoDetailFontSize);
        SceneTextStyle.SetShadow(theme, context, TurnInfoDetail);
    }

    private static StyleBoxTexture CreateMenuScrim(Color shade)
    {
        var gradient = new Gradient
        {
            Offsets = [0f, ScrimMiddleOffset, 1f],
            Colors =
            [
                new Color(shade, 0f),
                new Color(shade, ScrimMiddleAlpha),
                new Color(shade, ScrimEdgeAlpha),
            ],
        };

        return new StyleBoxTexture
        {
            Texture = new GradientTexture2D { Gradient = gradient, Width = ScrimGradientWidth, Height = 1 },
        };
    }
}
