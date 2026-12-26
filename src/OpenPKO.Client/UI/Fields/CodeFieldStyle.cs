using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI.Fields;

public static class CodeFieldStyle
{
    public static readonly StringName CodeField = "CodeField";

    private const int CodeFontSize = 15;

    private const int CodeGlyphSpacing = 4;

    private static readonly StringName LineEditType = "LineEdit";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(CodeField, LineEditType);
        theme.SetFont("font", CodeField, context.Get(ThemeRegistry.Mono, FontWeight.Medium, CodeGlyphSpacing));
        theme.SetFontSize("font_size", CodeField, CodeFontSize);
    }
}
