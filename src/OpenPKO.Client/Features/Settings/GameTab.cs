using Godot;
using OpenPKO.Client.Core;

namespace OpenPKO.Client.Features.Settings;

public partial class GameTab : SettingsTab
{
    private ClientSettings _settings = null!;

    [Export] public CheckBox MountsCheckBox { get; set; } = null!;

    public void Setup(ClientSettings settings)
    {
        _settings = settings;
    }

    public override void _EnterTree()
    {
        _settings.MountsShownChanged += RefreshSettings;
    }

    public override void _ExitTree()
    {
        _settings.MountsShownChanged -= RefreshSettings;
    }

    public override void _Ready()
    {
        MountsCheckBox.Toggled += _settings.ChangeMountsShown;

        RefreshSettings();
    }

    public override void ResetToDefaults()
    {
        _settings.ResetMountsShown();
    }

    private void RefreshSettings()
    {
        MountsCheckBox.SetPressedNoSignal(_settings.AreMountsShown);
    }
}
