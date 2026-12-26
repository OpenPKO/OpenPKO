using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Fields;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.MainMenu.Servers;

public static class ServerFormStyle
{
    public static readonly StringName Panel = "ServerFormPanel";

    public static readonly StringName Title = "ServerFormTitle";

    public static readonly StringName FieldLabel = "FormSceneFieldLabel";

    public static readonly StringName Field = "FormSceneField";

    public static readonly StringName MonoField = "MonoFormSceneField";

    private const int TitleFontSize = 15;

    private const int TitleGlyphSpacing = 3;

    private const int FieldLabelFontSize = 13;

    private const int FieldFontSize = 19;

    private const int MonoFieldFontSize = 17;

    private const int HorizontalContentMargin = Spacing.Space20;

    private const int VerticalContentMargin = Spacing.Space16;

    private const int FieldHorizontalContentMargin = Spacing.Space12;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Panel, PanelContainerType);
        theme.SetStylebox("panel", Panel, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.SceneFormBackground),
            context.Get(ThemeRegistry.SceneFormBorder),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.RowRadius),
            HorizontalContentMargin,
            VerticalContentMargin));

        theme.SetTypeVariation(Title, LabelType);
        theme.SetColor("font_color", Title, context.Get(ThemeRegistry.SceneAccentText));
        theme.SetFont("font", Title, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, TitleGlyphSpacing));
        theme.SetFontSize("font_size", Title, TitleFontSize);

        theme.SetTypeVariation(FieldLabel, SceneFieldStyle.Label);
        theme.SetFontSize("font_size", FieldLabel, FieldLabelFontSize);

        var fieldBox = SceneFieldStyle.CreateLineStyleBox(
            context.Get(ThemeRegistry.SceneFormFieldBackground),
            context.Get(ThemeRegistry.SceneFormFieldBorder),
            context.Get(ThemeRegistry.ControlRadius),
            FieldHorizontalContentMargin);

        theme.SetTypeVariation(Field, SceneFieldStyle.Field);
        theme.SetFontSize("font_size", Field, FieldFontSize);
        theme.SetStylebox("normal", Field, fieldBox);
        theme.SetStylebox("read_only", Field, fieldBox);

        theme.SetTypeVariation(MonoField, Field);
        theme.SetFont("font", MonoField, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("font_size", MonoField, MonoFieldFontSize);
    }
}
