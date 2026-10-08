using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI;

public static class FocusStyle
{
    public static StyleBoxFlat Create(ThemeContext context, int cornerRadius)
    {
        var box = new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = context.Get(ThemeRegistry.FocusRing)
        };

        box.SetBorderWidthAll((int)context.Get(ThemeRegistry.FocusRingWidth));
        box.SetCornerRadiusAll(cornerRadius);
        box.SetContentMarginAll(0);

        return box;
    }
}
