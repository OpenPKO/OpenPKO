using Godot;

namespace OpenPKO.Client.UI;

public static class LabelStyleFactory
{
    private static readonly StringName LabelType = "Label";

    public static void Add(Theme theme, StringName name, Color color, Font font, int fontSize)
    {
        theme.SetTypeVariation(name, LabelType);
        theme.SetColor("font_color", name, color);
        theme.SetFont("font", name, font);
        theme.SetFontSize("font_size", name, fontSize);
    }

    public static void AddVariant(Theme theme, StringName name, StringName baseName, Color? color = null,
        Font? font = null, int? fontSize = null)
    {
        theme.SetTypeVariation(name, baseName);

        if (color is { } fontColor)
        {
            theme.SetColor("font_color", name, fontColor);
        }

        if (font != null)
        {
            theme.SetFont("font", name, font);
        }

        if (fontSize is { } size)
        {
            theme.SetFontSize("font_size", name, size);
        }
    }
}
