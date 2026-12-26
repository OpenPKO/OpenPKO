using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public static class CharacterDescriptionRowStyle
{
    public static readonly StringName Row = "CharacterDescriptionRow";

    public static readonly StringName Portrait = "CharacterDescriptionRowPortrait";

    public static readonly StringName PortraitName = "CharacterDescriptionRowPortraitName";

    public static readonly StringName Name = "CharacterDescriptionRowName";

    public static readonly StringName Text = "CharacterDescriptionRowText";

    private const int RowVerticalMargin = 14;

    private const int PortraitNameFontSize = 18;

    private const int PortraitNameGlyphSpacing = 3;

    private const int NameFontSize = 24;

    private const int TextFontSize = 18;

    private const int TextLineSpacing = 9;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        var borderWidth = context.Get(ThemeRegistry.BorderWidth);
        var row = StyleBoxFactory.CreateFlat(Colors.Transparent, StyleBoxFactory.SquareCorner, 0, RowVerticalMargin);

        row.BorderColor = context.Get(ThemeRegistry.SceneCharacterDescriptionRowDivider);
        row.BorderWidthBottom = borderWidth;

        theme.SetTypeVariation(Row, PanelContainerType);
        theme.SetStylebox("panel", Row, row);

        theme.SetTypeVariation(Portrait, PanelContainerType);
        theme.SetStylebox("panel", Portrait, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.SceneRowBackground),
            context.Get(ThemeRegistry.SceneRowBorder),
            borderWidth,
            context.Get(ThemeRegistry.WindowRadius)));

        theme.SetTypeVariation(PortraitName, LabelType);
        theme.SetColor("font_color", PortraitName, context.Get(ThemeRegistry.SceneTextTertiary));
        theme.SetFont("font", PortraitName,
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, PortraitNameGlyphSpacing));
        theme.SetFontSize("font_size", PortraitName, PortraitNameFontSize);

        theme.SetTypeVariation(Name, LabelType);
        theme.SetColor("font_color", Name, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", Name, context.Get(ThemeRegistry.Display, FontWeight.Bold));
        theme.SetFontSize("font_size", Name, NameFontSize);
        SceneTextStyle.SetShadow(theme, context, Name);

        theme.SetTypeVariation(Text, LabelType);
        theme.SetColor("font_color", Text, context.Get(ThemeRegistry.SceneTextSecondary));
        theme.SetFont("font", Text, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Text, TextFontSize);
        theme.SetConstant("line_spacing", Text, TextLineSpacing);
        SceneTextStyle.SetShadow(theme, context, Text);
    }
}
