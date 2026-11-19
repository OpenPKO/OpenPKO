using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Lobby.Create.Widgets;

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
