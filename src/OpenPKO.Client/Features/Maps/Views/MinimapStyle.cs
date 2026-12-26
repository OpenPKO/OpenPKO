using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Maps.Views;

public static class MinimapStyle
{
    public static readonly StringName Ring = "MinimapRing";

    public static readonly StringName Map = "MinimapMap";

    public static readonly StringName North = "MinimapNorth";

    public static readonly StringName NorthText = "MinimapNorthText";

    public static readonly StringName Plate = "MinimapPlate";

    public static readonly StringName PlateText = "MinimapPlateText";

    public static readonly StringName Place = "MinimapPlace";

    public static readonly StringName PlaceText = "MinimapPlaceText";

    private const int RingWidth = 3;

    private const int HaloWidth = 2;

    private const int NorthRadius = 11;

    private const int PlateHorizontalMargin = 6;

    private const int PlateVerticalMargin = 2;

    private const int PlaceHorizontalMargin = 12;

    private const int PlaceVerticalMargin = 4;

    private const int NorthFontSize = 12;

    private const int PlateFontSize = 11;

    private const int PlaceFontSize = 16;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var controlRadius = context.Get(ThemeRegistry.ControlRadius);
        var rowRadius = context.Get(ThemeRegistry.RowRadius);
        var rowBackground = context.Get(ThemeRegistry.SceneRowBackground);

        var ring = StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.OverlayInk),
            context.Get(ThemeRegistry.MinimapHalo), HaloWidth, controlRadius + RingWidth + HaloWidth);

        ring.SetExpandMarginAll(RingWidth + HaloWidth);

        theme.SetTypeVariation(Ring, PanelType);
        theme.SetStylebox("panel", Ring, ring);

        theme.SetTypeVariation(Map, PanelType);
        theme.SetStylebox("panel", Map, StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.MapWater), controlRadius));

        var north = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.HudPortraitBackground), NorthRadius);

        north.CornerDetail = StyleBoxFactory.CornerDetail;

        theme.SetTypeVariation(North, PanelType);
        theme.SetStylebox("panel", North, north);
        LabelStyleFactory.Add(theme, NorthText, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold), NorthFontSize);

        theme.SetTypeVariation(Plate, PanelContainerType);
        theme.SetStylebox("panel", Plate,
            StyleBoxFactory.CreateFlat(rowBackground, rowRadius, PlateHorizontalMargin, PlateVerticalMargin));
        LabelStyleFactory.Add(theme, PlateText, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), PlateFontSize);
        SceneTextStyle.SetSmallShadow(theme, context, PlateText);

        theme.SetTypeVariation(Place, PanelContainerType);
        theme.SetStylebox("panel", Place,
            StyleBoxFactory.CreateFlat(rowBackground, rowRadius, PlaceHorizontalMargin, PlaceVerticalMargin));
        LabelStyleFactory.Add(theme, PlaceText, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold), PlaceFontSize);
        SceneTextStyle.SetSmallShadow(theme, context, PlaceText);
    }
}
