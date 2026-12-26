using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class CheckBoxStyle
{
    private const string IconFolder = "res://UI/Assets/CheckBox";

    private const int ContentMargin = Spacing.Space4;

    private const int Separation = Spacing.Space8;

    private static readonly StringName CheckBoxType = "CheckBox";

    public static void Build(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.TextPrimary);
        var emptyBox = new StyleBoxEmpty();
        var hoverBox = new StyleBoxFlat { BgColor = context.Get(ThemeRegistry.ControlBackgroundHover) };

        emptyBox.SetContentMarginAll(ContentMargin);
        hoverBox.SetContentMarginAll(ContentMargin);
        hoverBox.SetCornerRadiusAll(context.Get(ThemeRegistry.ControlRadius));

        ButtonStates.SetTextColors(theme, CheckBoxType, rest: text, hover: text,
            disabled: context.Get(ThemeRegistry.ControlTextDisabled));
        theme.SetColor("checkbox_checked_color", CheckBoxType, context.Get(ThemeRegistry.ControlChecked));
        theme.SetColor("checkbox_unchecked_color", CheckBoxType, context.Get(ThemeRegistry.ControlIcon));

        theme.SetIcon("unchecked", CheckBoxType, LoadIcon("Unchecked"));
        theme.SetIcon("checked", CheckBoxType, LoadIcon("Checked"));
        theme.SetIcon("unchecked_disabled", CheckBoxType, LoadIcon("UncheckedDisabled"));
        theme.SetIcon("checked_disabled", CheckBoxType, LoadIcon("CheckedDisabled"));

        theme.SetConstant("h_separation", CheckBoxType, Separation);

        theme.SetStylebox("normal", CheckBoxType, emptyBox);
        theme.SetStylebox("pressed", CheckBoxType, emptyBox);
        theme.SetStylebox("disabled", CheckBoxType, emptyBox);
        theme.SetStylebox("hover", CheckBoxType, hoverBox);
        theme.SetStylebox("hover_pressed", CheckBoxType, hoverBox);
        theme.SetStylebox("focus", CheckBoxType, FocusRing.Create(context, context.Get(ThemeRegistry.ControlRadius)));
    }

    private static Texture2D LoadIcon(string name)
    {
        return GD.Load<Texture2D>($"{IconFolder}/{name}.svg");
    }
}
