using Godot;

namespace Top.Client.UI.Buttons;

public partial class IconCaptionButton : CaptionButton
{
    [Export] public Control Layout { get; set; } = null!;

    [Export] public Label IconLabel { get; set; } = null!;

    public bool IsToggled
    {
        get => ThemeTypeVariation == IconCaptionButtonStyle.ToggledButton;
        set => ThemeTypeVariation = value ? IconCaptionButtonStyle.ToggledButton : IconCaptionButtonStyle.Button;
    }

    public void Show(string icon, string caption)
    {
        IconLabel.Text = icon;
        Caption.Text = caption;
    }

    public override void _Ready()
    {
        Layout.MinimumSizeChanged += FitLayout;

        FitLayout();
    }

    protected override void ApplyFontColor(Color color)
    {
        base.ApplyFontColor(color);

        IconLabel.AddThemeColorOverride("font_color", color);
    }

    private void FitLayout()
    {
        CustomMinimumSize = Layout.GetCombinedMinimumSize();
    }
}
