using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI.Popups;

public static class PopupStyle
{
    public static readonly StringName Modal = "ModalPopup";

    public static readonly StringName Window = "WindowPopup";

    public static readonly StringName Scrim = "ModalScrim";

    private static readonly StringName PopupPanelType = "PopupPanel";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var emptyBox = new StyleBoxEmpty();
        var scrimBox = new StyleBoxFlat { BgColor = context.Get(ThemeRegistry.Scrim) };

        emptyBox.SetContentMarginAll(0);
        scrimBox.SetContentMarginAll(0);

        theme.SetTypeVariation(Modal, PopupPanelType);
        theme.SetStylebox("panel", Modal, emptyBox);

        theme.SetTypeVariation(Scrim, PanelType);
        theme.SetStylebox("panel", Scrim, scrimBox);

        theme.SetTypeVariation(Window, PopupPanelType);
        theme.SetStylebox("panel", Window, CreateShadowRoomBox(context.Get(ThemeRegistry.WindowShadow)));
    }

    private static StyleBoxEmpty CreateShadowRoomBox(ThemeShadow shadow)
    {
        return new StyleBoxEmpty
        {
            ContentMarginLeft = Mathf.Max(0f, shadow.Size - shadow.Offset.X),
            ContentMarginRight = Mathf.Max(0f, shadow.Size + shadow.Offset.X),
            ContentMarginTop = Mathf.Max(0f, shadow.Size - shadow.Offset.Y),
            ContentMarginBottom = Mathf.Max(0f, shadow.Size + shadow.Offset.Y)
        };
    }
}
