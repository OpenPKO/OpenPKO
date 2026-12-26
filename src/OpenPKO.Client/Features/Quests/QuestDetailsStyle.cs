using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Quests;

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
