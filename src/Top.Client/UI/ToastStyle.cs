using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI;

public static class ToastStyle
{
    public static readonly StringName Toast = "Toast";

    public static readonly StringName Text = "ToastText";

    private const int HorizontalContentMargin = Spacing.Space24;

    private const int VerticalContentMargin = Spacing.Space12;

    private const int FontSize = 18;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var box = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.ToastBackground),
            context.Get(ThemeRegistry.ToastBorder),
            (int)context.Get(ThemeRegistry.BorderWidth),
            (int)context.Get(ThemeRegistry.ToastRadius),
            HorizontalContentMargin,
            VerticalContentMargin);

        box.CornerDetail = StyleBoxFactory.CornerDetail;

        theme.SetTypeVariation(Toast, PanelContainerType);
        theme.SetStylebox("panel", Toast, box);

        LabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.ToastText),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), FontSize);
    }
}
