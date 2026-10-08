using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI.Popups;

public static class PopupStyle
{
    public static readonly StringName Modal = "ModalPopup";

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
    }
}
