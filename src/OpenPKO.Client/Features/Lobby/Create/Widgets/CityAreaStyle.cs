using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public static class CityAreaStyle
{
    public static readonly StringName CityArea = "CityArea";

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(CityArea, ButtonType);
        ButtonStates.SetBoxes(theme, CityArea, rest: empty, hover: empty, focus: empty);
    }
}
