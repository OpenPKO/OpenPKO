using Godot;
using Top.Client.UI.Theming;
using Top.Client.UI;

namespace Top.Client.Features.MainMenu.Lists;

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

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName LabelType = "Label";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var rest = CreateRowStyleBox(context, ThemeRegistry.SceneRowBackground, ThemeRegistry.SceneRowBorder);

        theme.SetTypeVariation(Row, ButtonType);
        theme.SetStylebox("normal", Row, rest);
        theme.SetStylebox("disabled", Row, rest);
        theme.SetStylebox("hover", Row,
            CreateRowStyleBox(context, ThemeRegistry.SceneControlBackgroundHover, ThemeRegistry.SceneRowBorder));
        theme.SetStylebox("pressed", Row, CreateRowStyleBox(context,
            ThemeRegistry.SceneRowBackgroundSelected, ThemeRegistry.SceneRowBorderSelected));
        theme.SetStylebox("hover_pressed", Row,
            CreateRowStyleBox(context, ThemeRegistry.SceneControlBackgroundHover, ThemeRegistry.SceneRowBorderSelected));
        theme.SetStylebox("focus", Row, StyleBoxFactory.CreateEmpty());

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
            (int)context.Get(ThemeRegistry.BorderWidth),
            (int)context.Get(ThemeRegistry.RowRadius),
            verticalMargin: VerticalContentMargin);

        box.ContentMarginLeft = StartContentMargin;
        box.ContentMarginRight = EndContentMargin;

        return box;
    }
}
