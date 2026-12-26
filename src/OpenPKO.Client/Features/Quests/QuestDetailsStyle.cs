using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Quests;

public static class QuestDetailsStyle
{
    public static readonly StringName Title = "QuestDetailsTitle";

    private const int TitleFontSize = 24;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Title, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), TitleFontSize);
    }
}
