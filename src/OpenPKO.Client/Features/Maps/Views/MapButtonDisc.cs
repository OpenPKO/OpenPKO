using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Maps.Views;

public static class MapButtonDisc
{
    private const int RingWidth = 2;

    private const int ShadowSize = 5;

    private const int ShadowOffsetY = 2;

    private const int PressedShadowSize = 2;

    private const int PressedShadowOffsetY = 1;

    private const int PressedContentMarginTop = 2;

    public static StyleBoxFlat Create(ThemeContext context, Color ring, int diameter)
    {
        var box = StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.HudPortraitBackground), ring, RingWidth,
            (diameter / 2) + RingWidth - 1);

        box.SetExpandMarginAll(RingWidth);
        box.ShadowColor = context.Get(ThemeRegistry.HudShadow);
        box.ShadowSize = ShadowSize;
        box.ShadowOffset = new Vector2(0f, ShadowOffsetY);
        box.CornerDetail = StyleBoxFactory.CornerDetail;

        return box;
    }

    public static StyleBoxFlat CreatePressed(ThemeContext context, Color ring, int diameter)
    {
        var box = Create(context, ring, diameter);

        box.BgColor = context.Get(ThemeRegistry.OverlayShade);
        box.ShadowSize = PressedShadowSize;
        box.ShadowOffset = new Vector2(0f, PressedShadowOffsetY);
        box.ContentMarginTop = PressedContentMarginTop;

        return box;
    }
}
