using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Maps.Views;

public static class NpcListWindowStyle
{
    public static readonly StringName Empty = "NpcListWindowEmpty";

    private const int EmptyFontSize = 14;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Empty, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), EmptyFontSize);
    }
}
