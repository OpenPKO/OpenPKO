using Godot;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.MainMenu.Lists;

public static class FadingListStyle
{
    public static readonly StringName ScrollBar = "FadingListScrollBar";

    public static readonly StringName EmptyHint = "EmptyListHint";

    private const int EmptyHintFontSize = 18;

    private static readonly StringName ScrollBarType = "VScrollBar";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        var track = StyleBoxFactory.CreateEmpty(horizontalMargin: Spacing.Space2);

        theme.SetTypeVariation(ScrollBar, ScrollBarType);
        theme.SetStylebox("scroll", ScrollBar, track);
        theme.SetStylebox("scroll_focus", ScrollBar, track);
        theme.SetStylebox("grabber", ScrollBar, CreateThumbStyleBox(context, ThemeRegistry.SceneScrollBarThumb));
        theme.SetStylebox("grabber_highlight", ScrollBar,
            CreateThumbStyleBox(context, ThemeRegistry.SceneScrollBarThumbHover));
        theme.SetStylebox("grabber_pressed", ScrollBar,
            CreateThumbStyleBox(context, ThemeRegistry.SceneScrollBarThumbPressed));

        theme.SetTypeVariation(EmptyHint, LabelType);
        theme.SetColor("font_color", EmptyHint, context.Get(ThemeRegistry.SceneTextSecondary));
        theme.SetFont("font", EmptyHint, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", EmptyHint, EmptyHintFontSize);
        theme.SetStylebox("normal", EmptyHint, StyleBoxFactory.CreateEmpty(Spacing.Space20, Spacing.Space20));
    }

    private static StyleBoxFlat CreateThumbStyleBox(ThemeContext context, ColorKey color)
    {
        return StyleBoxFactory.CreateFlat(context.Get(color), context.Get(ThemeRegistry.ScrollBarRadius));
    }
}
