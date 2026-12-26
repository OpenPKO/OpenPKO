using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Chat;

public static class SpeechBubbleStyle
{
    public static readonly StringName Panel = "SpeechBubble";

    public static readonly StringName Text = "SpeechBubbleText";

    private const int HorizontalMargin = 9;

    private const int VerticalMargin = 5;

    private const int FontSize = 14;

    private const int LineHeight = 18;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var font = context.Get(ThemeRegistry.Body, FontWeight.Medium);

        theme.SetTypeVariation(Panel, PanelContainerType);
        theme.SetStylebox("panel", Panel, StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ChatBackground),
            context.Get(ThemeRegistry.ControlRadius), HorizontalMargin, VerticalMargin));

        RichTextLabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.ChatLocal), font, FontSize);
        theme.SetConstant("line_separation", Text,
            Mathf.Max(LineHeight - Mathf.RoundToInt(font.GetHeight(FontSize)), 0));
    }
}
