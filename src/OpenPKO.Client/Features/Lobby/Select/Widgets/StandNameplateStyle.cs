using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Lobby.Select.Widgets;

public static class StandNameplateStyle
{
    public static readonly StringName Plate = "StandNameplate";

    public static readonly StringName SelectedPlate = "SelectedStandNameplate";

    public static readonly StringName FadedPlate = "FadedStandNameplate";

    public static readonly StringName Name = "StandNameplateName";

    public static readonly StringName Detail = "StandNameplateDetail";

    public static readonly StringName Mark = "StandNameplateMark";

    private const int NameFontSize = 22;

    private const int DetailFontSize = 15;

    private const int HorizontalContentMargin = Spacing.Space20;

    private const int VerticalContentMargin = Spacing.Space12;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LabelType = "Label";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Plate, PanelContainerType);
        theme.SetStylebox("panel", Plate, CreatePlateStyleBox(context,
            ThemeRegistry.SceneStandNameplateBackground, ThemeRegistry.SceneStandNameplateBorder));

        theme.SetTypeVariation(SelectedPlate, Plate);
        theme.SetStylebox("panel", SelectedPlate, CreatePlateStyleBox(context,
            ThemeRegistry.SceneStandNameplateBackgroundSelected, ThemeRegistry.SceneStandNameplateBorderSelected));

        theme.SetTypeVariation(FadedPlate, Plate);
        theme.SetStylebox("panel", FadedPlate, CreatePlateStyleBox(context,
            ThemeRegistry.SceneStandNameplateBackgroundFaded, ThemeRegistry.SceneStandNameplateBorderFaded));

        theme.SetTypeVariation(Name, LabelType);
        theme.SetColor("font_color", Name, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", Name, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Name, NameFontSize);

        theme.SetTypeVariation(Detail, LabelType);
        theme.SetColor("font_color", Detail, context.Get(ThemeRegistry.SceneTextSecondary));
        theme.SetFont("font", Detail, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Detail, DetailFontSize);

        var markShadow = context.Get(ThemeRegistry.SelectionMarkShadow);
        var mark = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.AccentNormal), StyleBoxFactory.SquareCorner);

        mark.ShadowColor = context.Get(ThemeRegistry.SelectionMarkShadowColor);
        mark.ShadowSize = markShadow.Size;
        mark.ShadowOffset = markShadow.Offset;

        theme.SetTypeVariation(Mark, PanelType);
        theme.SetStylebox("panel", Mark, mark);
    }

    private static StyleBoxFlat CreatePlateStyleBox(ThemeContext context, ColorKey background, ColorKey border)
    {
        return StyleBoxFactory.CreateBordered(
            context.Get(background),
            context.Get(border),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.RowRadius),
            HorizontalContentMargin,
            VerticalContentMargin);
    }
}
