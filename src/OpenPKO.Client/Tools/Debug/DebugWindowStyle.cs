using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Tools.Debug;

public static class DebugWindowStyle
{
    public static readonly StringName Window = "DebugWindow";

    private const int TitleHeight = 32;

    private const int TitleFontSize = 15;

    private const int CloseIconSize = 16;

    private const int SideBorderMargin = Spacing.Space4;

    private static readonly StringName WindowType = "Window";

    public static void Build(Theme theme, ThemeContext context)
    {
        var border = CreateBorderStyleBox(context);

        theme.SetTypeVariation(Window, WindowType);
        theme.SetStylebox("embedded_border", Window, border);
        theme.SetStylebox("embedded_unfocused_border", Window, border);
        theme.SetColor("title_color", Window, context.Get(ThemeRegistry.TextPrimary));
        theme.SetFont("title_font", Window, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("title_font_size", Window, TitleFontSize);
        theme.SetConstant("title_height", Window, TitleHeight);
        theme.SetIcon("close", Window, CreateCloseIcon(context.Get(ThemeRegistry.TextPrimary)));
        theme.SetIcon("close_pressed", Window, CreateCloseIcon(context.Get(ThemeRegistry.AccentText)));
    }

    private static ImageTexture CreateCloseIcon(Color color)
    {
        var image = Image.CreateEmpty(CloseIconSize, CloseIconSize, false, Image.Format.Rgba8);

        for (var i = 3; i < CloseIconSize - 3; i++)
        {
            foreach (var offset in new[] { 0, 1 })
            {
                image.SetPixel(i + offset, i, color);
                image.SetPixel(CloseIconSize - 1 - i - offset, i, color);
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    private static StyleBoxFlat CreateBorderStyleBox(ThemeContext context)
    {
        var box = new StyleBoxFlat
        {
            BgColor = context.Get(ThemeRegistry.WindowBackground),
            BorderColor = context.Get(ThemeRegistry.WindowBorder),
            ExpandMarginLeft = SideBorderMargin,
            ExpandMarginRight = SideBorderMargin,
            ExpandMarginTop = TitleHeight,
            ExpandMarginBottom = SideBorderMargin
        };

        box.SetBorderWidthAll(context.Get(ThemeRegistry.BorderWidth));
        box.SetCornerRadiusAll(context.Get(ThemeRegistry.WindowRadius));

        return box;
    }
}
