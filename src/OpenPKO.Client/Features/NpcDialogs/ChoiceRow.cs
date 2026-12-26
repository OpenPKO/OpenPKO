using Godot;

namespace OpenPKO.Client.Features.NpcDialogs;

public partial class ChoiceRow : NpcDialogRow
{
    private static readonly StringName FontColorName = "font_color";

    [Export] public Label TextLabel { get; set; } = null!;

    public string Text
    {
        get => TextLabel.Text;
        set => TextLabel.Text = value;
    }

    protected override void ShowState()
    {
        base.ShowState();

        var colorName = Disabled ? ChoiceRowStyle.DisabledTextColorName
            : IsFocused || IsHovered() ? ChoiceRowStyle.HoverTextColorName
            : ChoiceRowStyle.TextColorName;

        TextLabel.AddThemeColorOverride(FontColorName, GetThemeColor(colorName));
    }
}
