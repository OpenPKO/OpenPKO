using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI.Fields;

public static class SceneFieldStyle
{
    public static readonly StringName Field = "SceneField";

    public static readonly StringName CodeField = "CodeSceneField";

    public static readonly StringName Label = "SceneFieldLabel";

    private const int FieldFontSize = 22;

    private const int CodeFontSize = 24;

    private const int CodeGlyphSpacing = 7;

    private const int LabelFontSize = 14;

    private const int LabelGlyphSpacing = 3;

    private const int LineWidth = 2;

    private const int FieldHorizontalContentMargin = Spacing.Space12;

    private static readonly StringName LineEditType = "LineEdit";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        AddField(theme, context);

        theme.SetTypeVariation(CodeField, Field);
        theme.SetFont("font", CodeField, context.Get(ThemeRegistry.Mono, FontWeight.Medium, CodeGlyphSpacing));
        theme.SetFontSize("font_size", CodeField, CodeFontSize);

        theme.SetTypeVariation(Label, LabelType);
        theme.SetColor("font_color", Label, context.Get(ThemeRegistry.SceneTextSecondary));
        theme.SetFont("font", Label, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, LabelGlyphSpacing));
        theme.SetFontSize("font_size", Label, LabelFontSize);
    }

    public static void SetTextColors(Theme theme, ThemeContext context, StringName name)
    {
        var text = context.Get(ThemeRegistry.SceneTextPrimary);

        theme.SetColor("font_color", name, text);
        theme.SetColor("font_selected_color", name, text);
        theme.SetColor("caret_color", name, text);
        theme.SetColor("font_placeholder_color", name, context.Get(ThemeRegistry.SceneTextPlaceholder));
    }

    private static void AddField(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);
        var box = CreateLineStyleBox(context.Get(ThemeRegistry.SceneFieldBackground),
            context.Get(ThemeRegistry.SceneFieldBorder), radius, FieldHorizontalContentMargin);

        theme.SetTypeVariation(Field, LineEditType);
        SetTextColors(theme, context, Field);
        theme.SetColor("font_uneditable_color", Field, context.Get(ThemeRegistry.SceneFieldTextReadOnly));

        theme.SetFont("font", Field, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Field, FieldFontSize);

        theme.SetStylebox("normal", Field, box);
        theme.SetStylebox("read_only", Field, box);
        theme.SetStylebox("focus", Field,
            CreateLineStyleBox(Colors.Transparent, context.Get(ThemeRegistry.AccentNormal), radius, 0));
    }

    public static StyleBoxFlat CreateLineStyleBox(Color background, Color line, int radius, int horizontalMargin)
    {
        return new StyleBoxFlat
        {
            BgColor = background,
            DrawCenter = background.A > 0,
            BorderColor = line,
            BorderWidthBottom = LineWidth,
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            ContentMarginLeft = horizontalMargin,
            ContentMarginRight = horizontalMargin,
            ContentMarginTop = 0,
            ContentMarginBottom = 0
        };
    }
}
