using Godot;

namespace OpenPKO.Client.UI;

public static class RichTextLabelStyleFactory
{
    private static readonly StringName RichTextLabelType = "RichTextLabel";

    public static void Add(Theme theme, StringName name, Color color, Font font, int fontSize)
    {
        theme.SetTypeVariation(name, RichTextLabelType);
        theme.SetColor("default_color", name, color);
        theme.SetFont("normal_font", name, font);
        theme.SetFontSize("normal_font_size", name, fontSize);
        theme.SetStylebox("normal", name, StyleBoxFactory.CreateEmpty());
    }
}
