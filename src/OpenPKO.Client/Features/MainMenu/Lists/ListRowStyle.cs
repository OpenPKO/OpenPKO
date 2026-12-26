using Godot;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.MainMenu.Lists;

public static class ListRowStyle
{
    public static readonly StringName Row = "ListRow";

    public static readonly StringName Title = "ListRowTitle";

    public static readonly StringName Detail = "ListRowDetail";

    public static readonly StringName MonoDetail = "MonoListRowDetail";

    public static readonly StringName SelectedMark = "ListRowSelectedMark";

    private const int TitleFontSize = 22;

    private const int DetailFontSize = 14;

    private const int StartContentMargin = Spacing.Space20;

    private const int EndContentMargin = Spacing.Space8;

    private const int VerticalContentMargin = Spacing.Space12;

    private static readonly StringName LabelType = "Label";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var rest = CreateRowStyleBox(context, ThemeRegistry.SceneRowBackground, ThemeRegistry.SceneRowBorder);

        theme.SetTypeVariation(Row, PressablePanelStyle.PressablePanel);
        theme.SetStylebox(PressablePanelStyle.NormalName, Row, rest);
        theme.SetStylebox(PressablePanelStyle.DisabledName, Row, rest);
        theme.SetStylebox(PressablePanelStyle.HoverName, Row,
            CreateRowStyleBox(context, ThemeRegistry.SceneControlBackgroundHover, ThemeRegistry.SceneRowBorder));
        theme.SetStylebox(PressablePanelStyle.PressedName, Row, CreateRowStyleBox(context,
            ThemeRegistry.SceneRowBackgroundSelected, ThemeRegistry.SceneRowBorderSelected));
        theme.SetStylebox(PressablePanelStyle.HoverPressedName, Row,
            CreateRowStyleBox(context, ThemeRegistry.SceneControlBackgroundHover, ThemeRegistry.SceneRowBorderSelected));
        theme.SetStylebox(PressablePanelStyle.FocusName, Row, StyleBoxFactory.CreateEmpty());

        theme.SetTypeVariation(Title, LabelType);
        theme.SetColor("font_color", Title, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", Title, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Title, TitleFontSize);

        theme.SetTypeVariation(Detail, LabelType);
        theme.SetColor("font_color", Detail, context.Get(ThemeRegistry.SceneTextTertiary));
        theme.SetFont("font", Detail, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Detail, DetailFontSize);

        theme.SetTypeVariation(MonoDetail, Detail);
        theme.SetFont("font", MonoDetail, context.Get(ThemeRegistry.Mono, FontWeight.Medium));

        theme.SetTypeVariation(SelectedMark, PanelType);
        theme.SetStylebox("panel", SelectedMark,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.AccentNormal), StyleBoxFactory.SquareCorner));
    }

    private static StyleBoxFlat CreateRowStyleBox(ThemeContext context, ColorKey background, ColorKey border)
    {
        var box = StyleBoxFactory.CreateBordered(
            context.Get(background),
            context.Get(border),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.RowRadius),
            verticalMargin: VerticalContentMargin);

        box.ContentMarginLeft = StartContentMargin;
        box.ContentMarginRight = EndContentMargin;

        return box;
    }
}
