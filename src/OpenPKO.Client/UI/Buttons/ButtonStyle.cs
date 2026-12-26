using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI.Buttons;

public static class ButtonStyle
{
    public static readonly StringName Primary = "PrimaryButton";

    public static readonly StringName Secondary = "SecondaryButton";

    public static readonly StringName Destructive = "DestructiveButton";

    public static readonly StringName Ghost = "GhostButton";

    public static readonly StringName ScenePrimary = "ScenePrimaryButton";

    public static readonly StringName SceneDestructive = "SceneDestructiveButton";

    private const int FontSize = 16;

    private const int HorizontalContentMargin = Spacing.Space20;

    private const int VerticalContentMargin = Spacing.Space8;

    private const int SceneFontSize = 22;

    private const int SceneGlyphSpacing = 3;

    private const int SceneHorizontalContentMargin = Spacing.Space24;

    private const int SceneVerticalContentMargin = 0;

    private const int SceneFocusExpandMargin = Spacing.Space4;

    private static readonly StringName BaseType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        AddButtonVariation(theme, context, Primary,
            normal: StateColors.Solid(
                background: context.Get(ThemeRegistry.AccentNormal),
                text: context.Get(ThemeRegistry.TextOnAccent)),
            hover: StateColors.Solid(
                background: context.Get(ThemeRegistry.AccentHover),
                text: context.Get(ThemeRegistry.TextOnAccent)),
            disabled: StateColors.Solid(
                background: context.Get(ThemeRegistry.AccentDisabled),
                text: context.Get(ThemeRegistry.TextOnAccentDisabled)));

        AddButtonVariation(theme, context, Secondary,
            normal: new StateColors(
                Background: Colors.Transparent,
                Border: context.Get(ThemeRegistry.ControlBorder),
                Text: context.Get(ThemeRegistry.TextSecondary)),
            hover: new StateColors(
                Background: context.Get(ThemeRegistry.ControlBackgroundHover),
                Border: context.Get(ThemeRegistry.ControlBorderHover),
                Text: context.Get(ThemeRegistry.TextPrimary)),
            disabled: new StateColors(
                Background: Colors.Transparent,
                Border: context.Get(ThemeRegistry.ControlBorderDisabled),
                Text: context.Get(ThemeRegistry.TextDisabled)));

        AddButtonVariation(theme, context, Destructive,
            normal: StateColors.Solid(
                background: context.Get(ThemeRegistry.DestructiveNormal),
                text: context.Get(ThemeRegistry.TextOnDestructive)),
            hover: StateColors.Solid(
                background: context.Get(ThemeRegistry.DestructiveHover),
                text: context.Get(ThemeRegistry.TextOnDestructive)),
            disabled: StateColors.Solid(
                background: context.Get(ThemeRegistry.DestructiveDisabled),
                text: context.Get(ThemeRegistry.TextOnDestructiveDisabled)));

        AddButtonVariation(theme, context, Ghost,
            normal: StateColors.Solid(
                background: Colors.Transparent,
                text: context.Get(ThemeRegistry.TextPrimary)),
            hover: StateColors.Solid(
                background: context.Get(ThemeRegistry.ControlBackgroundHover),
                text: context.Get(ThemeRegistry.TextPrimary)),
            disabled: StateColors.Solid(
                background: Colors.Transparent,
                text: context.Get(ThemeRegistry.TextDisabled)));

        AddSceneButtonVariation(theme, context, ScenePrimary, baseType: Primary);
        AddSceneButtonVariation(theme, context, SceneDestructive, baseType: Destructive);
    }

    private static void AddButtonVariation(
        Theme theme,
        ThemeContext context,
        StringName name,
        StateColors normal,
        StateColors hover,
        StateColors disabled)
    {
        var hoverBox = CreateStyleBox(context, hover);

        theme.SetTypeVariation(name, BaseType);

        theme.SetFont("font", name, context.Get(ThemeRegistry.Body, FontWeight.Bold));
        theme.SetFontSize("font_size", name, FontSize);

        ButtonStates.SetTextColors(theme, name, rest: normal.Text, hover: hover.Text, disabled: disabled.Text);

        theme.SetStylebox("normal", name, CreateStyleBox(context, normal));
        theme.SetStylebox("hover", name, hoverBox);
        theme.SetStylebox("pressed", name, hoverBox);
        theme.SetStylebox("disabled", name, CreateStyleBox(context, disabled));
        theme.SetStylebox("focus", name, CreateFocusStyleBox(context));
    }

    private static void AddSceneButtonVariation(Theme theme, ThemeContext context, StringName name, StringName baseType)
    {
        var hoverBox = AddShadow(context, CreateSceneStyleBox(theme, "hover", baseType));
        var focusBox = (StyleBoxFlat)theme.GetStylebox("focus", baseType).Duplicate();

        focusBox.BorderColor = context.Get(ThemeRegistry.SceneHighlightNormal);
        focusBox.SetExpandMarginAll(SceneFocusExpandMargin);

        theme.SetTypeVariation(name, baseType);

        theme.SetFont("font", name, context.Get(ThemeRegistry.Caps, FontWeight.Bold, SceneGlyphSpacing));
        theme.SetFontSize("font_size", name, SceneFontSize);

        theme.SetStylebox("normal", name, AddShadow(context, CreateSceneStyleBox(theme, "normal", baseType)));
        theme.SetStylebox("hover", name, hoverBox);
        theme.SetStylebox("pressed", name, hoverBox);
        theme.SetStylebox("disabled", name, CreateSceneStyleBox(theme, "disabled", baseType));
        theme.SetStylebox("focus", name, focusBox);
    }

    private static StyleBox CreateStyleBox(ThemeContext context, StateColors colors)
    {
        if (colors.Border.A > 0)
        {
            return CreateBorderedStyleBox(context, colors);
        }

        var box = new StyleBoxFlat
        {
            BgColor = colors.Background,
            CornerDetail = StyleBoxFactory.CornerDetail,
            ContentMarginLeft = HorizontalContentMargin,
            ContentMarginRight = HorizontalContentMargin,
            ContentMarginTop = VerticalContentMargin,
            ContentMarginBottom = VerticalContentMargin
        };

        box.SetCornerRadiusAll(context.Get(ThemeRegistry.ButtonRadius));

        return box;
    }

    private static RoundedRectStyleBox CreateBorderedStyleBox(ThemeContext context, StateColors colors)
    {
        return new RoundedRectStyleBox
        {
            BackgroundColor = colors.Background,
            BorderColor = colors.Border,
            BorderWidth = context.Get(ThemeRegistry.BorderWidth),
            CornerRadius = context.Get(ThemeRegistry.ButtonRadius),
            ContentMarginLeft = HorizontalContentMargin,
            ContentMarginRight = HorizontalContentMargin,
            ContentMarginTop = VerticalContentMargin,
            ContentMarginBottom = VerticalContentMargin
        };
    }

    private static StyleBoxFlat CreateFocusStyleBox(ThemeContext context)
    {
        var box = FocusRing.Create(context, context.Get(ThemeRegistry.ButtonRadius));

        box.CornerDetail = StyleBoxFactory.CornerDetail;

        return box;
    }

    private static StyleBoxFlat CreateSceneStyleBox(Theme theme, StringName boxName, StringName baseType)
    {
        var box = (StyleBoxFlat)theme.GetStylebox(boxName, baseType).Duplicate();

        box.ContentMarginLeft = SceneHorizontalContentMargin;
        box.ContentMarginRight = SceneHorizontalContentMargin;
        box.ContentMarginTop = SceneVerticalContentMargin;
        box.ContentMarginBottom = SceneVerticalContentMargin;

        return box;
    }

    private static StyleBoxFlat AddShadow(ThemeContext context, StyleBoxFlat box)
    {
        var shadow = context.Get(ThemeRegistry.RaisedShadow);

        box.ShadowColor = context.Get(ThemeRegistry.RaisedShadowColor);
        box.ShadowSize = shadow.Size;
        box.ShadowOffset = shadow.Offset;

        return box;
    }

    private record StateColors(Color Background, Color Border, Color Text)
    {
        public static StateColors Solid(Color background, Color text)
        {
            return new StateColors(background, Colors.Transparent, text);
        }
    }
}
