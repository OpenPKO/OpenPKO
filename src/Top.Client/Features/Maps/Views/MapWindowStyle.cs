using System.Globalization;
using Godot;
using Top.Client.Features.Characters;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Maps.Views;

public static class MapWindowStyle
{
    public static readonly StringName Map = "MapWindowMap";

    public static readonly StringName Plate = "MapWindowPlate";

    public static readonly StringName PlateText = "MapWindowPlateText";

    public static readonly StringName ZoomButton = "MapWindowZoomButton";

    public static readonly StringName LayersButton = "MapWindowLayersButton";

    public static readonly StringName ToggledLayersButton = "ToggledMapWindowLayersButton";

    public static readonly StringName Layers = "MapWindowLayers";

    public static readonly StringName LayersHeading = "MapWindowLayersHeading";

    public static readonly StringName LayerCheckBox = "MapWindowLayerCheckBox";

    public static readonly StringName AreaLabels = "MapWindowAreaLabels";

    public static readonly StringName Tip = "MapWindowTip";

    public static readonly StringName TipTitle = "MapWindowTipTitle";

    public static readonly StringName TipHeading = "MapWindowTipHeading";

    public static readonly StringName TipText = "MapWindowTipText";

    public static readonly StringName TipLevel = "MapWindowTipLevel";

    public static readonly StringName FontName = "font";

    public static readonly StringName CityFontSizeName = "city_font_size";

    public static readonly StringName FontSizeName = "font_size";

    public static readonly StringName CityColorName = "city_color";

    public static readonly StringName ColorName = "color";

    public static readonly StringName OutlineColorName = "outline_color";

    public static readonly StringName OutlineSizeName = "outline_size";

    public static readonly StringName LevelEvenName = "level_even";

    private const int PlateHorizontalMargin = 12;

    private const int PlateVerticalMargin = 4;

    private const int PlateFontSize = 12;

    private const int MapButtonSize = 24;

    private const int ZoomButtonFontSize = 18;

    private const int ZoomSignLiftMargin = 3;

    private const int CityLabelFontSize = 17;

    private const int AreaLabelFontSize = 13;

    private const int AreaLabelGlyphSpacing = 2;

    private const int AreaLabelOutlineSize = 4;

    private const int TipHorizontalMargin = Spacing.Space8;

    private const int TipVerticalMargin = Spacing.Space4;

    private const int TipFontSize = 13;

    private const int LayersLeftMargin = 10;

    private const int LayersHorizontalMargin = 12;

    private const int LayersVerticalMargin = 6;

    private const int LayersHeadingFontSize = 12;

    private const int LayerFontSize = 13;

    private const int LayerCheckSeparation = Spacing.Space8;

    private const int LayersIconWidth = 11;

    private const int LayersIconHeight = 10;

    private const int CheckSize = 14;

    private const string LayersIconShapes =
        "<rect width='11' height='2' rx='1' fill='#ffffff'/>"
        + "<rect y='4' width='11' height='2' rx='1' fill='#ffffff'/>"
        + "<rect y='8' width='11' height='2' rx='1' fill='#ffffff'/>";

    private static readonly string[] RestIconColorNames = ["icon_normal_color", "icon_focus_color"];

    private static readonly string[] HoverIconColorNames =
        ["icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color"];

    private static readonly string[] CheckBoxStateNames =
        ["normal", "pressed", "hover", "hover_pressed", "disabled", "focus"];

    private static readonly StringName ControlType = "Control";

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName CheckBoxType = "CheckBox";

    public static void Build(Theme theme, ThemeContext context)
    {
        var windowRadius = context.Get(ThemeRegistry.WindowRadius);
        var map = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.MapWater), StyleBoxFactory.SquareCorner);

        map.CornerRadiusBottomLeft = windowRadius;
        map.CornerRadiusBottomRight = windowRadius;

        theme.SetTypeVariation(Map, PanelType);
        theme.SetStylebox("panel", Map, map);

        theme.SetTypeVariation(Plate, PanelContainerType);
        theme.SetStylebox("panel", Plate, StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.SceneRowBackground),
            context.Get(ThemeRegistry.RowRadius), PlateHorizontalMargin, PlateVerticalMargin));
        LabelStyleFactory.Add(theme, PlateText, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), PlateFontSize);
        SceneTextStyle.SetSmallShadow(theme, context, PlateText);

        BuildMapButton(theme, ZoomButton, context, ZoomSignLiftMargin);
        theme.SetFont("font", ZoomButton, context.Get(ThemeRegistry.Caps, FontWeight.Bold));
        theme.SetFontSize("font_size", ZoomButton, ZoomButtonFontSize);

        SetLevelColors(theme, Map, context, context.Get(ThemeRegistry.OverlayInk));
        BuildAreaLabels(theme, context);
        BuildTip(theme, context);
        BuildLayers(theme, context);
    }

    public static StringName SelectLevelColorName(LevelColor color)
    {
        return NameplateStyle.FindLevelColorName(color) ?? LevelEvenName;
    }

    private static StyleBoxFlat BuildMapButton(Theme theme, StringName type, ThemeContext context, int liftMargin)
    {
        var ink = context.Get(ThemeRegistry.OverlayInk);
        var accent = context.Get(ThemeRegistry.HudAccent);
        var disabled = context.Get(ThemeRegistry.SceneTextDisabled);
        var disc = MapButtonDisc.Create(context, ink, MapButtonSize);
        var hoverDisc = MapButtonDisc.Create(context, accent, MapButtonSize);
        var pressedDisc = MapButtonDisc.CreatePressed(context, accent, MapButtonSize);
        var disabledDisc = MapButtonDisc.Create(context, disabled, MapButtonSize);

        foreach (var box in new[] { disc, hoverDisc, pressedDisc, disabledDisc })
        {
            box.ContentMarginBottom = liftMargin;
        }

        theme.SetTypeVariation(type, ButtonType);
        ButtonStates.SetBoxes(theme, type, disc, hoverDisc, StyleBoxFactory.CreateEmpty());
        theme.SetStylebox("pressed", type, pressedDisc);
        theme.SetStylebox("disabled", type, disabledDisc);
        ButtonStates.SetTextColors(theme, type, rest: ink, hover: accent, disabled: disabled);
        SetIconColors(theme, type, RestIconColorNames, ink);
        SetIconColors(theme, type, HoverIconColorNames, accent);
        theme.SetColor("icon_disabled_color", type, disabled);

        return hoverDisc;
    }

    private static void BuildLayers(Theme theme, ThemeContext context)
    {
        var accent = context.Get(ThemeRegistry.HudAccent);
        var label = context.Get(ThemeRegistry.ItemTooltipTextLabel);
        var text = context.Get(ThemeRegistry.ItemTooltipTextPrimary);
        var hoverDisc = BuildMapButton(theme, LayersButton, context, 0);

        theme.SetIcon("icon", LayersButton, CreateIcon(LayersIconWidth, LayersIconHeight, LayersIconShapes));
        theme.SetTypeVariation(ToggledLayersButton, LayersButton);
        theme.SetStylebox("normal", ToggledLayersButton, hoverDisc);
        ButtonStates.SetRestTextColor(theme, ToggledLayersButton, accent);
        SetIconColors(theme, ToggledLayersButton, RestIconColorNames, accent);

        var panel = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.ItemTooltipBackground),
            context.Get(ThemeRegistry.ItemTooltipBorder),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.ItemTooltipRadius),
            LayersHorizontalMargin,
            LayersVerticalMargin);

        panel.ContentMarginLeft = LayersLeftMargin;

        theme.SetTypeVariation(Layers, PanelContainerType);
        theme.SetStylebox("panel", Layers, panel);
        LabelStyleFactory.Add(theme, LayersHeading, label, context.Get(ThemeRegistry.Caps, FontWeight.Bold),
            LayersHeadingFontSize);

        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(LayerCheckBox, CheckBoxType);
        theme.SetFont("font", LayerCheckBox, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", LayerCheckBox, LayerFontSize);
        ButtonStates.SetTextColors(theme, LayerCheckBox, rest: text, hover: text,
            disabled: context.Get(ThemeRegistry.SceneTextDisabled));
        theme.SetConstant("h_separation", LayerCheckBox, LayerCheckSeparation);

        foreach (var state in CheckBoxStateNames)
        {
            theme.SetStylebox(state, LayerCheckBox, empty);
        }

        theme.SetIcon("checked", LayerCheckBox, CreateIcon(CheckSize, CheckSize,
            $"<rect width='14' height='14' rx='3' {Fill(accent)}/>"
            + $"<path d='M4 7.2 6.2 9.4 10.2 4.8' fill='none' {Stroke(context.Get(ThemeRegistry.HudAccentText))}"
            + " stroke-width='2'/>"));
        theme.SetIcon("unchecked", LayerCheckBox, CreateIcon(CheckSize, CheckSize,
            $"<rect x='0.75' y='0.75' width='12.5' height='12.5' rx='2.25' fill='none' {Stroke(label)}"
            + " stroke-width='1.5'/>"));
    }

    private static void SetIconColors(Theme theme, StringName type, string[] names, Color color)
    {
        foreach (var name in names)
        {
            theme.SetColor(name, type, color);
        }
    }

    private static ImageTexture CreateIcon(int width, int height, string shapes)
    {
        var image = new Image();

        image.LoadSvgFromString(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{height}'>{shapes}</svg>");

        return ImageTexture.CreateFromImage(image);
    }

    private static string Fill(Color color)
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"fill='#{color.ToHtml(false)}' fill-opacity='{color.A}'");
    }

    private static string Stroke(Color color)
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"stroke='#{color.ToHtml(false)}' stroke-opacity='{color.A}'");
    }

    private static void BuildAreaLabels(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(AreaLabels, ControlType);
        theme.SetFont(FontName, AreaLabels, context.Get(ThemeRegistry.Caps, FontWeight.Bold, AreaLabelGlyphSpacing));
        theme.SetFontSize(CityFontSizeName, AreaLabels, CityLabelFontSize);
        theme.SetFontSize(FontSizeName, AreaLabels, AreaLabelFontSize);
        theme.SetColor(CityColorName, AreaLabels, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetColor(ColorName, AreaLabels, context.Get(ThemeRegistry.SceneTextSecondary));
        theme.SetColor(OutlineColorName, AreaLabels, context.Get(ThemeRegistry.MapMarkerOutline));
        theme.SetConstant(OutlineSizeName, AreaLabels, AreaLabelOutlineSize);
    }

    private static void BuildTip(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.ItemTooltipTextPrimary);

        theme.SetTypeVariation(Tip, PanelContainerType);
        theme.SetStylebox("panel", Tip, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.ItemTooltipBackground),
            context.Get(ThemeRegistry.ItemTooltipBorder),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.ItemTooltipRadius),
            TipHorizontalMargin,
            TipVerticalMargin));

        LabelStyleFactory.Add(theme, TipTitle, context.Get(ThemeRegistry.HudAccent),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold), TipFontSize);
        LabelStyleFactory.AddVariant(theme, TipHeading, TipTitle, context.Get(ThemeRegistry.ItemTooltipTextLabel));
        LabelStyleFactory.AddVariant(theme, TipLevel, TipTitle, text);
        LabelStyleFactory.Add(theme, TipText, text, context.Get(ThemeRegistry.Body, FontWeight.Medium), TipFontSize);
        SetLevelColors(theme, TipLevel, context, text);
    }

    public static void SetLevelColors(Theme theme, StringName type, ThemeContext context, Color even)
    {
        theme.SetColor(NameplateStyle.LevelHighestName, type, context.Get(ThemeRegistry.LevelHighest));
        theme.SetColor(NameplateStyle.LevelHigherName, type, context.Get(ThemeRegistry.LevelHigher));
        theme.SetColor(NameplateStyle.LevelHighName, type, context.Get(ThemeRegistry.LevelHigh));
        theme.SetColor(LevelEvenName, type, even);
        theme.SetColor(NameplateStyle.LevelLowName, type, context.Get(ThemeRegistry.LevelLow));
        theme.SetColor(NameplateStyle.LevelLowerName, type, context.Get(ThemeRegistry.LevelLower));
        theme.SetColor(NameplateStyle.LevelLowestName, type, context.Get(ThemeRegistry.LevelLowest));
    }
}
