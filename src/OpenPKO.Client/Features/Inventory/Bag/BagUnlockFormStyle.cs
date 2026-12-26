using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Inventory.Bag;

public static class BagUnlockFormStyle
{
    public static readonly StringName Form = "BagUnlockForm";

    public static readonly StringName Text = "BagUnlockFormText";

    private const int TextFontSize = 13;

    private const int HorizontalContentMargin = Spacing.Space16;

    private const int VerticalContentMargin = Spacing.Space8;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        var form = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.BagUnlockFormBackground),
            StyleBoxFactory.SquareCorner, HorizontalContentMargin, VerticalContentMargin);

        form.BorderColor = context.Get(ThemeRegistry.BagUnlockFormBorder);
        form.BorderWidthBottom = context.Get(ThemeRegistry.BorderWidth);

        theme.SetTypeVariation(Form, PanelContainerType);
        theme.SetStylebox("panel", Form, form);

        theme.SetTypeVariation(Text, LabelType);
        theme.SetColor("font_color", Text, context.Get(ThemeRegistry.AccentText));
        theme.SetFont("font", Text, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Text, TextFontSize);
    }
}
