using Godot;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.MainMenu.Lists;

public static class InlineConfirmationStyle
{
    public static readonly StringName Panel = "InlineConfirmation";

    public static readonly StringName Question = "InlineConfirmationQuestion";

    private const int QuestionFontSize = 17;

    private const int StartContentMargin = Spacing.Space20;

    private const int ContentMargin = Spacing.Space12;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        var panel = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.SceneDestructiveBackground),
            context.Get(ThemeRegistry.SceneDestructiveBorder),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.RowRadius),
            ContentMargin,
            ContentMargin);

        panel.ContentMarginLeft = StartContentMargin;

        theme.SetTypeVariation(Panel, PanelContainerType);
        theme.SetStylebox("panel", Panel, panel);

        theme.SetTypeVariation(Question, LabelType);
        theme.SetColor("font_color", Question, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", Question, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Question, QuestionFontSize);
    }
}
