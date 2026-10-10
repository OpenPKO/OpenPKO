using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI;

public static class FocusStyle
{
    public static StyleBoxFlat Create(ThemeContext context, int cornerRadius)
    {
        return Create(context, cornerRadius, ThemeRegistry.FocusRing);
    }

    public static StyleBoxFlat CreateForScene(ThemeContext context, int cornerRadius)
    {
        return Create(context, cornerRadius, ThemeRegistry.SceneHighlightNormal);
    }

    private static StyleBoxFlat Create(ThemeContext context, int cornerRadius, ColorKey ring)
    {
        var box = new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = context.Get(ring)
        };

        box.SetBorderWidthAll(context.Get(ThemeRegistry.FocusRingWidth));
        box.SetCornerRadiusAll(cornerRadius);
        box.SetContentMarginAll(0);

        return box;
    }
}
