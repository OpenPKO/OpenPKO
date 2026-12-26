using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public static class CharacterAreaStyle
{
    public static readonly StringName CharacterArea = "CharacterArea";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(CharacterArea, PressablePanelStyle.PressablePanel);
    }
}
