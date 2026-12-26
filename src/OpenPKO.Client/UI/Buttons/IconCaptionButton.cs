using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.UI.Buttons;

public partial class IconCaptionButton : CaptionButton
{
    [Export] public Control Layout { get; set; } = null!;

    [Export] public Label IconLabel { get; set; } = null!;

    public bool IsToggled
    {
        get => ThemeTypeVariation == IconCaptionButtonStyle.ToggledButton;
        set => ThemeTypeVariation = value ? IconCaptionButtonStyle.ToggledButton : IconCaptionButtonStyle.Button;
    }

    public void SetCaption(Localizer localizer, string icon, string captionKey)
    {
        IconLabel.Text = icon;
        localizer.Bind(Caption, Label.PropertyName.Text, captionKey);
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
