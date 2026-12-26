using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hotbars;

public static class HotbarViewStyle
{
    public static readonly StringName PageSign = "HotbarPageSign";

    public static readonly StringName PageNumber = "HotbarPageNumber";

    public static readonly StringName PageArrow = "HotbarPageArrow";

    public static readonly StringName ArrowColorName = "arrow_color";

    public static readonly StringName DisabledArrowColorName = "arrow_disabled_color";

    private const int PageNumberFontSize = 15;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(PageSign, PanelType);
        theme.SetStylebox("panel", PageSign, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.HotbarSlotCellBackground), context.Get(ThemeRegistry.HotbarSlotCellBorder),
            context.Get(ThemeRegistry.BorderWidth), context.Get(ThemeRegistry.ItemCellRadius)));

        LabelStyleFactory.Add(theme, PageNumber, context.Get(ThemeRegistry.AccentNormal),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold), PageNumberFontSize);

        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(PageArrow, ButtonType);
        ButtonStates.SetBoxes(theme, PageArrow, empty, empty, empty);
        theme.SetColor(ArrowColorName, PageArrow, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetColor(DisabledArrowColorName, PageArrow, context.Get(ThemeRegistry.SceneTextDisabled));
    }
}
