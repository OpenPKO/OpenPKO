using Godot;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Quests;

public static class ObjectiveListStyle
{
    public static readonly StringName List = "ObjectiveList";

    public static readonly StringName Name = "ObjectiveListName";

    public static readonly StringName Count = "ObjectiveListCount";

    public static readonly StringName Text = "ObjectiveListText";

    public static readonly StringName FlashColorName = "flash_color";

    public static readonly StringName FlashBackgroundColorName = "flash_background_color";

    private const int NameFontSize = 14;

    private const int CountFontSize = 12;

    private const int TextFontSize = 14;

    private static readonly StringName VBoxContainerType = "VBoxContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(List, VBoxContainerType);
        theme.SetColor(FlashBackgroundColorName, List, context.Get(ThemeRegistry.ObjectiveListBackgroundFlash));

        LabelStyleFactory.Add(theme, Name, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), NameFontSize);
        LabelStyleFactory.Add(theme, Count, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), CountFontSize);
        theme.SetColor(FlashColorName, Count, context.Get(ThemeRegistry.ObjectiveListTextFlash));

        theme.SetTypeVariation(Text, QuestTextStyle.Text);
        theme.SetColor("default_color", Text, context.Get(ThemeRegistry.TextPrimary));
        theme.SetFont("normal_font", Text, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("normal_font_size", Text, TextFontSize);
        theme.SetFontSize("bold_font_size", Text, TextFontSize);
    }
}
