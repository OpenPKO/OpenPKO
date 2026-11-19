using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Lobby.Create.Widgets;

public static class CharacterAreaStyle
{
    public static readonly StringName CharacterArea = "CharacterArea";

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(CharacterArea, ButtonType);
        ButtonStates.SetBoxes(theme, CharacterArea, rest: empty, hover: empty, focus: empty);
    }
}
