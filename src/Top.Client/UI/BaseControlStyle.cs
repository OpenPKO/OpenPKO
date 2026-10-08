using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI;

public static class BaseControlStyle
{
    public static readonly StringName HBoxGap4 = "HBoxGap4";

    public static readonly StringName HBoxGap8 = "HBoxGap8";

    public static readonly StringName HBoxGap12 = "HBoxGap12";

    public static readonly StringName HBoxGap16 = "HBoxGap16";

    public static readonly StringName HBoxGap24 = "HBoxGap24";

    public static readonly StringName VBoxGap4 = "VBoxGap4";

    public static readonly StringName VBoxGap8 = "VBoxGap8";

    public static readonly StringName VBoxGap12 = "VBoxGap12";

    public static readonly StringName VBoxGap16 = "VBoxGap16";

    public static readonly StringName VBoxGap24 = "VBoxGap24";

    public static readonly StringName Inset8 = "Inset8";

    public static readonly StringName Inset12 = "Inset12";

    public static readonly StringName Inset16 = "Inset16";

    public static readonly StringName Inset20 = "Inset20";

    public static readonly StringName Inset24 = "Inset24";

    private const int ButtonFontSize = 13;

    private const int ButtonHorizontalContentMargin = Spacing.Space12;

    private const int ButtonVerticalContentMargin = Spacing.Space8;

    private const int CheckBoxContentMargin = Spacing.Space4;

    private const int CheckBoxSeparation = Spacing.Space8;

    private const int FieldHorizontalContentMargin = Spacing.Space12;

    private const int FieldVerticalContentMargin = Spacing.Space4;

    private static readonly StringName LabelType = "Label";

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName CheckBoxType = "CheckBox";

    private static readonly StringName LineEditType = "LineEdit";

    private static readonly StringName ScrollBarType = "VScrollBar";

    private static readonly StringName HBoxType = "HBoxContainer";

    private static readonly StringName VBoxType = "VBoxContainer";

    private static readonly StringName MarginType = "MarginContainer";

    private static readonly string[] MarginNames = ["margin_left", "margin_top", "margin_right", "margin_bottom"];

    private static readonly string[] PressableTextColorNames =
        ["font_color", "font_focus_color", "font_hover_color", "font_hover_pressed_color", "font_pressed_color"];

    private static readonly GapVariation[] Gaps =
    [
        new GapVariation(HBoxGap4, HBoxType, Spacing.Space4),
        new GapVariation(HBoxGap8, HBoxType, Spacing.Space8),
        new GapVariation(HBoxGap12, HBoxType, Spacing.Space12),
        new GapVariation(HBoxGap16, HBoxType, Spacing.Space16),
        new GapVariation(HBoxGap24, HBoxType, Spacing.Space24),
        new GapVariation(VBoxGap4, VBoxType, Spacing.Space4),
        new GapVariation(VBoxGap8, VBoxType, Spacing.Space8),
        new GapVariation(VBoxGap12, VBoxType, Spacing.Space12),
        new GapVariation(VBoxGap16, VBoxType, Spacing.Space16),
        new GapVariation(VBoxGap24, VBoxType, Spacing.Space24)
    ];

    private static readonly InsetVariation[] Insets =
    [
        new InsetVariation(Inset8, Spacing.Space8),
        new InsetVariation(Inset12, Spacing.Space12),
        new InsetVariation(Inset16, Spacing.Space16),
        new InsetVariation(Inset20, Spacing.Space20),
        new InsetVariation(Inset24, Spacing.Space24)
    ];

    public static void Build(Theme theme, ThemeContext context)
    {
        AddLabel(theme, context);
        AddButton(theme, context);
        AddCheckBox(theme, context);
        AddLineEdit(theme, context);
        AddScrollBar(theme, context);

        foreach (var gap in Gaps)
        {
            AddGapVariation(theme, gap);
        }

        foreach (var inset in Insets)
        {
            AddInsetVariation(theme, inset);
        }
    }

    private static void AddLabel(Theme theme, ThemeContext context)
    {
        theme.SetColor("font_color", LabelType, context.Get(ThemeRegistry.TextPrimary));
    }

    private static void AddButton(Theme theme, ThemeContext context)
    {
        var hoverBox =
            CreateButtonStyleBox(context, ThemeRegistry.ButtonBackgroundHover, ThemeRegistry.ButtonBorderHover);

        foreach (var colorName in PressableTextColorNames)
        {
            theme.SetColor(colorName, ButtonType, context.Get(ThemeRegistry.TextPrimary));
        }

        theme.SetColor("font_disabled_color", ButtonType, context.Get(ThemeRegistry.ControlTextDisabled));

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
        hoverBox.SetCornerRadiusAll((int)context.Get(ThemeRegistry.ControlRadius));

        foreach (var colorName in PressableTextColorNames)
        {
            theme.SetColor(colorName, CheckBoxType, context.Get(ThemeRegistry.TextPrimary));
        }

        theme.SetColor("font_disabled_color", CheckBoxType, context.Get(ThemeRegistry.ControlTextDisabled));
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
        theme.SetStylebox("scroll", ScrollBarType, CreateScrollBarStyleBox(context, ThemeRegistry.ScrollBarTrack));
        theme.SetStylebox("grabber", ScrollBarType, CreateScrollBarStyleBox(context, ThemeRegistry.ScrollBarThumb));
        theme.SetStylebox("grabber_highlight", ScrollBarType,
            CreateScrollBarStyleBox(context, ThemeRegistry.ScrollBarThumbHover));
        theme.SetStylebox("grabber_pressed", ScrollBarType,
            CreateScrollBarStyleBox(context, ThemeRegistry.ScrollBarThumbPressed));
    }

    private static StyleBoxFlat CreateButtonStyleBox(ThemeContext context, ColorKey background, ColorKey border)
    {
        return CreateBorderedStyleBox(context, background, border,
            ButtonHorizontalContentMargin, ButtonVerticalContentMargin);
    }

    private static StyleBoxFlat CreateFieldStyleBox(ThemeContext context, ColorKey background, ColorKey border)
    {
        return CreateBorderedStyleBox(context, background, border,
            FieldHorizontalContentMargin, FieldVerticalContentMargin);
    }

    private static StyleBoxFlat CreateBorderedStyleBox(
        ThemeContext context,
        ColorKey background,
        ColorKey border,
        int horizontalContentMargin,
        int verticalContentMargin)
    {
        var box = new StyleBoxFlat
        {
            BgColor = context.Get(background),
            BorderColor = context.Get(border),
            ContentMarginLeft = horizontalContentMargin,
            ContentMarginRight = horizontalContentMargin,
            ContentMarginTop = verticalContentMargin,
            ContentMarginBottom = verticalContentMargin
        };

        box.SetBorderWidthAll((int)context.Get(ThemeRegistry.BorderWidth));
        box.SetCornerRadiusAll((int)context.Get(ThemeRegistry.ControlRadius));

        return box;
    }

    private static StyleBoxFlat CreateScrollBarStyleBox(ThemeContext context, ColorKey background)
    {
        var box = new StyleBoxFlat { BgColor = context.Get(background) };

        box.SetCornerRadiusAll((int)context.Get(ThemeRegistry.ScrollBarRadius));
        box.SetContentMarginAll(0);

        return box;
    }

    private static StyleBoxFlat CreateControlFocusStyleBox(ThemeContext context)
    {
        return FocusStyle.Create(context, (int)context.Get(ThemeRegistry.ControlRadius));
    }

    private static void AddGapVariation(Theme theme, GapVariation gap)
    {
        theme.SetTypeVariation(gap.Name, gap.BaseType);
        theme.SetConstant("separation", gap.Name, gap.Step);
    }

    private static void AddInsetVariation(Theme theme, InsetVariation inset)
    {
        theme.SetTypeVariation(inset.Name, MarginType);

        foreach (var marginName in MarginNames)
        {
            theme.SetConstant(marginName, inset.Name, inset.Step);
        }
    }

    private record GapVariation(StringName Name, StringName BaseType, int Step);

    private record InsetVariation(StringName Name, int Step);
}
