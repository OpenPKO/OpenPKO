using Godot;
using Top.Client.UI;
using Top.Client.UI.Fields;
using Top.Client.UI.Theming;

namespace Top.Client.Features.MainMenu.Servers;

public static class SceneSearchFieldStyle
{
    public static readonly StringName Field = "SceneSearchField";

    public static readonly StringName Icon = "SceneSearchIcon";

    public static readonly StringName ClearButton = "SceneSearchClearButton";

    private const int FieldFontSize = 18;

    private const int IconFontSize = 22;

    private const int ClearButtonFontSize = 18;

    private static readonly StringName LineEditType = "LineEdit";

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var rowRadius = context.Get(ThemeRegistry.RowRadius);
        var buttonRadius = context.Get(ThemeRegistry.ButtonRadius);
        var fieldBox = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.SceneFieldBackground),
            context.Get(ThemeRegistry.SceneRowBorder),
            context.Get(ThemeRegistry.BorderWidth),
            rowRadius);

        fieldBox.ContentMarginLeft = Spacing.Space44;
        fieldBox.ContentMarginRight = Spacing.Space56;

        theme.SetTypeVariation(Field, LineEditType);
        SceneFieldStyle.SetTextColors(theme, context, Field);
        theme.SetFont("font", Field, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Field, FieldFontSize);
        theme.SetStylebox("normal", Field, fieldBox);
        theme.SetStylebox("read_only", Field, fieldBox);
        theme.SetStylebox("focus", Field, FocusStyle.CreateForScene(context, rowRadius));

        theme.SetTypeVariation(Icon, IconStyle.Icon);
        theme.SetColor("font_color", Icon, context.Get(ThemeRegistry.SceneTextTertiary));
        theme.SetFontSize("font_size", Icon, IconFontSize);

        theme.SetTypeVariation(ClearButton, ButtonType);
        ButtonStateStyle.SetTextColors(theme, ClearButton,
            rest: context.Get(ThemeRegistry.SceneTextSecondary),
            hover: context.Get(ThemeRegistry.SceneTextPrimary),
            disabled: context.Get(ThemeRegistry.SceneTextDisabled));
        ButtonStateStyle.SetBoxes(theme, ClearButton,
            rest: StyleBoxFactory.CreateEmpty(),
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.SceneControlBackgroundHover), buttonRadius),
            focus: FocusStyle.CreateForScene(context, buttonRadius));
        theme.SetFont("font", ClearButton, IconStyle.Font);
        theme.SetFontSize("font_size", ClearButton, ClearButtonFontSize);
    }
}
