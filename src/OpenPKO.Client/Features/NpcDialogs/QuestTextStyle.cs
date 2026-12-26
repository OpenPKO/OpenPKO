using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.NpcDialogs;

public static class QuestTextStyle
{
    public static readonly StringName Text = "QuestText";

    public static readonly StringName NpcColorName = "npc_color";

    public static readonly StringName PlaceColorName = "place_color";

    public static readonly StringName ItemColorName = "item_color";

    public static readonly StringName TargetColorName = "target_color";

    public static readonly StringName MutedColorName = "muted_color";

    public static readonly StringName LinkColorName = "link_color";

    private const int FontSize = 16;

    private const int LineSpacing = 5;

    private static readonly StringName RichTextLabelType = "RichTextLabel";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Text, RichTextLabelType);
        theme.SetColor("default_color", Text, context.Get(ThemeRegistry.TextSecondary));
        theme.SetFont("normal_font", Text, context.Get(ThemeRegistry.Body, FontWeight.Regular));
        theme.SetFont("bold_font", Text, context.Get(ThemeRegistry.Body, FontWeight.Bold));
        theme.SetFontSize("normal_font_size", Text, FontSize);
        theme.SetFontSize("bold_font_size", Text, FontSize);
        theme.SetConstant("line_separation", Text, LineSpacing);

        theme.SetColor(NpcColorName, Text, context.Get(ThemeRegistry.TextMarkupNpc));
        theme.SetColor(PlaceColorName, Text, context.Get(ThemeRegistry.TextMarkupPlace));
        theme.SetColor(ItemColorName, Text, context.Get(ThemeRegistry.TextMarkupItem));
        theme.SetColor(TargetColorName, Text, context.Get(ThemeRegistry.TextMarkupTarget));
        theme.SetColor(MutedColorName, Text, context.Get(ThemeRegistry.TextMarkupMuted));
        theme.SetColor(LinkColorName, Text, context.Get(ThemeRegistry.TextLink));
    }
}
