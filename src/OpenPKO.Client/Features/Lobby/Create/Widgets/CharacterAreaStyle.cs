using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Lobby.Create.Widgets;

public static class CharacterAreaStyle
{
    public static readonly StringName CharacterArea = "CharacterArea";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(CharacterArea, PressablePanelStyle.PressablePanel);
    }
}
