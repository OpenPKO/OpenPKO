using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.NpcDialogs;

public static class NpcDialogWindowStyle
{
    public static readonly StringName Section = "NpcDialogSection";

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Section, PanelContainerType);
        theme.SetStylebox("panel", Section, StyleBoxFactory.CreateTopDivider(
            context.Get(ThemeRegistry.WindowDivider),
            context.Get(ThemeRegistry.BorderWidth),
            topMargin: 0));
    }
}
