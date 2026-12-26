using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class WindowStyle
{
    public static readonly StringName Frame = "WindowFrame";

    public static readonly StringName ModalFrame = "ModalWindowFrame";

    public static readonly StringName TitleBar = "WindowTitleBar";

    public static readonly StringName Title = "WindowTitle";

    public static readonly StringName Note = "WindowNote";

    public static readonly StringName Footer = "WindowFooter";

    public static readonly StringName Divider = "WindowDivider";

    public static readonly StringName Text = "WindowText";

    public static readonly StringName SecondaryText = "SecondaryWindowText";

    public static readonly StringName Code = "WindowCode";

    private const int TitleFontSize = 15;

    private const int NoteFontSize = 11;

    private const int NoteGlyphSpacing = 2;

    private const int TextFontSize = 16;

    private const int TextLineSpacing = 5;

    private const int CodeFontSize = 12;

    private const int TitleBarStartContentMargin = Spacing.Space16;

    private const int TitleBarEndContentMargin = Spacing.Space8;

    private const int FooterHorizontalContentMargin = Spacing.Space16;

    private const int FooterVerticalContentMargin = Spacing.Space12;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Frame, PanelContainerType);
        theme.SetStylebox("panel", Frame,
            CreateFrameStyleBox(context, ThemeRegistry.WindowShadow, ThemeRegistry.WindowShadowColor));

        theme.SetTypeVariation(ModalFrame, Frame);
        theme.SetStylebox("panel", ModalFrame,
            CreateFrameStyleBox(context, ThemeRegistry.ModalShadow, ThemeRegistry.ModalShadowColor));

        theme.SetTypeVariation(TitleBar, PanelContainerType);
        theme.SetStylebox("panel", TitleBar, CreateTitleBarStyleBox(context));

        theme.SetTypeVariation(Footer, PanelContainerType);
        theme.SetStylebox("panel", Footer, CreateFooterStyleBox(context));

        theme.SetTypeVariation(Divider, PanelType);
        theme.SetStylebox("panel", Divider,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.WindowDivider), StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(Title, LabelType);
        theme.SetFont("font", Title, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Title, TitleFontSize);

        theme.SetTypeVariation(Note, LabelType);
        theme.SetColor("font_color", Note, context.Get(ThemeRegistry.TextLabel));
        theme.SetFont("font", Note, context.Get(ThemeRegistry.Caps, FontWeight.Bold, NoteGlyphSpacing));
        theme.SetFontSize("font_size", Note, NoteFontSize);

        theme.SetTypeVariation(Text, LabelType);
        theme.SetFont("font", Text, context.Get(ThemeRegistry.Body, FontWeight.Regular));
        theme.SetFontSize("font_size", Text, TextFontSize);
        theme.SetConstant("line_spacing", Text, TextLineSpacing);

        theme.SetTypeVariation(SecondaryText, Text);
        theme.SetColor("font_color", SecondaryText, context.Get(ThemeRegistry.TextSecondary));

        theme.SetTypeVariation(Code, LabelType);
        theme.SetColor("font_color", Code, context.Get(ThemeRegistry.TextLabel));
        theme.SetFont("font", Code, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("font_size", Code, CodeFontSize);
    }

    private static RoundedRectStyleBox CreateFrameStyleBox(ThemeContext context, ShadowKey shadowKey,
        ColorKey shadowColor)
    {
        var shadow = context.Get(shadowKey);
        var box = new RoundedRectStyleBox
        {
            BackgroundColor = context.Get(ThemeRegistry.WindowBackground),
            BorderColor = context.Get(ThemeRegistry.WindowBorder),
            BorderWidth = context.Get(ThemeRegistry.BorderWidth),
            CornerRadius = context.Get(ThemeRegistry.WindowRadius),
            ShadowColor = context.Get(shadowColor),
            ShadowSize = shadow.Size,
            ShadowOffset = shadow.Offset
        };

        box.SetContentMarginAll(0);

        return box;
    }

    private static StyleBoxFlat CreateTitleBarStyleBox(ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.WindowRadius);

        return new StyleBoxFlat
        {
            BgColor = context.Get(ThemeRegistry.WindowHeaderBackground),
            BorderColor = context.Get(ThemeRegistry.WindowHeaderBorder),
            BorderWidthBottom = context.Get(ThemeRegistry.BorderWidth),
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            ContentMarginLeft = TitleBarStartContentMargin,
            ContentMarginRight = TitleBarEndContentMargin,
            ContentMarginTop = 0,
            ContentMarginBottom = 0
        };
    }

    private static StyleBoxFlat CreateFooterStyleBox(ThemeContext context)
    {
        return new StyleBoxFlat
        {
            BgColor = Colors.Transparent,
            BorderColor = context.Get(ThemeRegistry.WindowDivider),
            BorderWidthTop = context.Get(ThemeRegistry.BorderWidth),
            ContentMarginLeft = FooterHorizontalContentMargin,
            ContentMarginRight = FooterHorizontalContentMargin,
            ContentMarginTop = FooterVerticalContentMargin,
            ContentMarginBottom = FooterVerticalContentMargin
        };
    }
}
