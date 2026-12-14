using Godot;
using Top.Client.Core;

namespace Top.Client.Features.Settings;

public partial class AudioTab : SettingsTab
{
    private ClientSettings _settings = null!;

    [Export] public HSlider MusicVolumeSlider { get; set; } = null!;

    [Export] public HSlider SoundVolumeSlider { get; set; } = null!;

    public void Setup(ClientSettings settings)
    {
        _settings = settings;
    }

    public override void _EnterTree()
    {
        _settings.VolumesChanged += RefreshSettings;
    }

    public override void _ExitTree()
    {
        _settings.VolumesChanged -= RefreshSettings;
    }

    public override void _Ready()
    {
        SetVolumeRange(MusicVolumeSlider);
        SetVolumeRange(SoundVolumeSlider);
        MusicVolumeSlider.ValueChanged += volume => _settings.ChangeMusicVolume((int)volume);
        SoundVolumeSlider.ValueChanged += volume => _settings.ChangeSoundVolume((int)volume);

        RefreshSettings();
    }

    public override void ResetToDefaults()
    {
        _settings.ResetMusicVolume();
        _settings.ResetSoundVolume();
    }

    private void RefreshSettings()
    {
        MusicVolumeSlider.SetValueNoSignal(_settings.MusicVolume);
        SoundVolumeSlider.SetValueNoSignal(_settings.SoundVolume);
    }

    private static void SetVolumeRange(HSlider slider)
    {
        slider.MaxValue = ClientSettings.MaxVolume;
        slider.TickCount = ClientSettings.MaxVolume + 1;
    }
}
