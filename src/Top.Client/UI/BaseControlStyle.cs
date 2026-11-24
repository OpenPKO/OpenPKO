using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI;

public static class BaseControlStyle
{
    private const int ButtonFontSize = 13;

    private const int ButtonHorizontalContentMargin = Spacing.Space12;

    private const int ButtonVerticalContentMargin = Spacing.Space8;

    private const int CheckBoxContentMargin = Spacing.Space4;

    private const int ScrollBarHalfWidth = Spacing.Space4;

    private const int CheckBoxSeparation = Spacing.Space8;

    private const int FieldHorizontalContentMargin = Spacing.Space12;

    private const int FieldVerticalContentMargin = Spacing.Space4;

    private static readonly StringName LabelType = "Label";

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName CheckBoxType = "CheckBox";

    private static readonly StringName LineEditType = "LineEdit";

    private static readonly StringName ScrollBarType = "VScrollBar";

    public static void Build(Theme theme, ThemeContext context)
    {
        AddLabel(theme, context);
        AddButton(theme, context);
        AddCheckBox(theme, context);
        AddLineEdit(theme, context);
        AddScrollBar(theme, context);
    }

    private static void AddLabel(Theme theme, ThemeContext context)
    {
        theme.SetColor("font_color", LabelType, context.Get(ThemeRegistry.TextPrimary));
    }

    private static void AddButton(Theme theme, ThemeContext context)
    {
        var hoverBox =
            CreateButtonStyleBox(context, ThemeRegistry.ButtonBackgroundHover, ThemeRegistry.ButtonBorderHover);

        SetPressableTextColors(theme, context, ButtonType);

        theme.SetFont("font", ButtonType, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", ButtonType, ButtonFontSize);

        theme.SetStylebox("normal", ButtonType,
            CreateButtonStyleBox(context, ThemeRegistry.ButtonBackground, ThemeRegistry.ButtonBorder));
        theme.SetStylebox("hover", ButtonType, hoverBox);
        theme.SetStylebox("pressed", ButtonType, hoverBox);
        theme.SetStylebox("disabled", ButtonType,
            CreateButtonStyleBox(context, ThemeRegistry.ButtonBackgroundDisabled, ThemeRegistry.ButtonBorderDisabled));
        theme.SetStylebox("focus", ButtonType, CreateControlFocusStyleBox(context));
    }

    private static void AddCheckBox(Theme theme, ThemeContext context)
    {
        var emptyBox = new StyleBoxEmpty();
        var hoverBox = new StyleBoxFlat { BgColor = context.Get(ThemeRegistry.ControlBackgroundHover) };

        emptyBox.SetContentMarginAll(CheckBoxContentMargin);
        hoverBox.SetContentMarginAll(CheckBoxContentMargin);
        hoverBox.SetCornerRadiusAll(context.Get(ThemeRegistry.ControlRadius));

        SetPressableTextColors(theme, context, CheckBoxType);
        theme.SetColor("checkbox_checked_color", CheckBoxType, context.Get(ThemeRegistry.ControlChecked));
        theme.SetColor("checkbox_unchecked_color", CheckBoxType, context.Get(ThemeRegistry.ControlIcon));

        theme.SetConstant("h_separation", CheckBoxType, CheckBoxSeparation);

        theme.SetStylebox("normal", CheckBoxType, emptyBox);
        theme.SetStylebox("pressed", CheckBoxType, emptyBox);
        theme.SetStylebox("disabled", CheckBoxType, emptyBox);
        theme.SetStylebox("hover", CheckBoxType, hoverBox);
        theme.SetStylebox("hover_pressed", CheckBoxType, hoverBox);
        theme.SetStylebox("focus", CheckBoxType, CreateControlFocusStyleBox(context));
    }

    private static void AddLineEdit(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.TextPrimary);

        theme.SetColor("font_color", LineEditType, text);
        theme.SetColor("font_selected_color", LineEditType, text);
        theme.SetColor("caret_color", LineEditType, text);
        theme.SetColor("clear_button_color_pressed", LineEditType, text);
        theme.SetColor("clear_button_color", LineEditType, context.Get(ThemeRegistry.ControlIcon));
        theme.SetColor("font_placeholder_color", LineEditType, context.Get(ThemeRegistry.TextPlaceholder));
        theme.SetColor("font_uneditable_color", LineEditType, context.Get(ThemeRegistry.ControlTextDisabled));
        theme.SetColor("selection_color", LineEditType, context.Get(ThemeRegistry.FieldSelection));

        theme.SetFont("font", LineEditType, context.Get(ThemeRegistry.Body, FontWeight.Medium));

        theme.SetStylebox("normal", LineEditType,
            CreateFieldStyleBox(context, ThemeRegistry.FieldBackground, ThemeRegistry.FieldBorder));
        theme.SetStylebox("read_only", LineEditType,
            CreateFieldStyleBox(context, ThemeRegistry.FieldBackgroundReadOnly, ThemeRegistry.FieldBorderReadOnly));
        theme.SetStylebox("focus", LineEditType, CreateControlFocusStyleBox(context));
    }

    private static void AddScrollBar(Theme theme, ThemeContext context)
    {
        var track = CreateScrollBarStyleBox(context, ThemeRegistry.ScrollBarTrack);

        track.ContentMarginLeft = ScrollBarHalfWidth;
        track.ContentMarginRight = ScrollBarHalfWidth;

        theme.SetStylebox("scroll", ScrollBarType, track);
        theme.SetStylebox("scroll_focus", ScrollBarType, track);
        theme.SetStylebox("grabber", ScrollBarType, CreateScrollBarStyleBox(context, ThemeRegistry.ScrollBarThumb));
        theme.SetStylebox("grabber_highlight", ScrollBarType,
            CreateScrollBarStyleBox(context, ThemeRegistry.ScrollBarThumbHover));
        theme.SetStylebox("grabber_pressed", ScrollBarType,
            CreateScrollBarStyleBox(context, ThemeRegistry.ScrollBarThumbPressed));
    }

    private static void SetPressableTextColors(Theme theme, ThemeContext context, StringName type)
    {
        var text = context.Get(ThemeRegistry.TextPrimary);

        ButtonStates.SetTextColors(theme, type, rest: text, hover: text,
            disabled: context.Get(ThemeRegistry.ControlTextDisabled));
    }

    private static RoundedRectStyleBox CreateButtonStyleBox(ThemeContext context, ColorKey background, ColorKey border)
    {
        return CreateBorderedStyleBox(context, background, border,
            ButtonHorizontalContentMargin, ButtonVerticalContentMargin);
    }

    private static RoundedRectStyleBox CreateFieldStyleBox(ThemeContext context, ColorKey background, ColorKey border)
    {
        return CreateBorderedStyleBox(context, background, border,
            FieldHorizontalContentMargin, FieldVerticalContentMargin);
    }

    private static RoundedRectStyleBox CreateBorderedStyleBox(
        ThemeContext context,
        ColorKey background,
        ColorKey border,
        int horizontalContentMargin,
        int verticalContentMargin)
    {
        return new RoundedRectStyleBox
        {
            BackgroundColor = context.Get(background),
            BorderColor = context.Get(border),
            BorderWidth = context.Get(ThemeRegistry.BorderWidth),
            CornerRadius = context.Get(ThemeRegistry.ControlRadius),
            ContentMarginLeft = horizontalContentMargin,
            ContentMarginRight = horizontalContentMargin,
            ContentMarginTop = verticalContentMargin,
            ContentMarginBottom = verticalContentMargin
        };
    }

    private static StyleBoxFlat CreateScrollBarStyleBox(ThemeContext context, ColorKey background)
    {
        var box = new StyleBoxFlat { BgColor = context.Get(background) };

        box.SetCornerRadiusAll(context.Get(ThemeRegistry.ScrollBarRadius));
        box.SetContentMarginAll(0);

        return box;
    }

    private static StyleBoxFlat CreateControlFocusStyleBox(ThemeContext context)
    {
        return FocusRing.Create(context, context.Get(ThemeRegistry.ControlRadius));
    }
}
