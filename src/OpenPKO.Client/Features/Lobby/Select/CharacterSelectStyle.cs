using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Buttons;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Select;

public static class CharacterSelectStyle
{
    public static readonly StringName Scrim = "CharacterSelectScrim";

    public static readonly StringName HeaderAccountName = "HeaderAccountName";

    public static readonly StringName HeaderDivider = "HeaderDivider";

    public static readonly StringName HeaderSceneAction = "HeaderSceneAction";

    public static readonly StringName HeaderActionIcon = "HeaderActionIcon";

    private const int AccountNameFontSize = 28;

    private const int ActionFontSize = 22;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Scrim, PanelType);
        theme.SetStylebox("panel", Scrim,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.SceneScrim), StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(HeaderAccountName, LabelType);
        theme.SetColor("font_color", HeaderAccountName, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", HeaderAccountName, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", HeaderAccountName, AccountNameFontSize);
        SceneTextStyle.SetShadow(theme, context, HeaderAccountName);

        theme.SetTypeVariation(HeaderDivider, PanelType);
        theme.SetStylebox("panel", HeaderDivider,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.SceneHeaderDivider), StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(HeaderSceneAction, SceneActionStyle.Action);
        theme.SetFontSize("font_size", HeaderSceneAction, ActionFontSize);

        theme.SetTypeVariation(HeaderActionIcon, IconStyle.Icon);
        theme.SetFontSize("font_size", HeaderActionIcon, ActionFontSize);
        SceneTextStyle.SetShadow(theme, context, HeaderActionIcon);
    }
}
