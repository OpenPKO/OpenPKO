using Godot;
using OpenPKO.Client.Core;

namespace OpenPKO.Client.Features.Settings;

public partial class AudioTab : SettingsTab
{
    private ClientSettings _settings = null!;

    [Export] public HSlider MusicVolumeSlider { get; set; } = null!;

    [Export] public HSlider SoundVolumeSlider { get; set; } = null!;

    [Export] public CheckBox BackgroundAudioCheckBox { get; set; } = null!;

    public void Setup(ClientSettings settings)
    {
        _settings = settings;
    }

    public override void _EnterTree()
    {
        _settings.VolumesChanged += RefreshSettings;
        _settings.BackgroundAudioChanged += RefreshSettings;
    }

    public override void _ExitTree()
    {
        _settings.VolumesChanged -= RefreshSettings;
        _settings.BackgroundAudioChanged -= RefreshSettings;
    }

    public override void _Ready()
    {
        SetVolumeRange(MusicVolumeSlider);
        SetVolumeRange(SoundVolumeSlider);
        MusicVolumeSlider.ValueChanged += volume => _settings.ChangeMusicVolume((int)volume);
        SoundVolumeSlider.ValueChanged += volume => _settings.ChangeSoundVolume((int)volume);
        BackgroundAudioCheckBox.Toggled += _settings.ChangeBackgroundAudio;

        RefreshSettings();
    }

    public override void ResetToDefaults()
    {
        _settings.ResetMusicVolume();
        _settings.ResetSoundVolume();
        _settings.ResetBackgroundAudio();
    }

    private void RefreshSettings()
    {
        MusicVolumeSlider.SetValueNoSignal(_settings.MusicVolume);
        SoundVolumeSlider.SetValueNoSignal(_settings.SoundVolume);
        BackgroundAudioCheckBox.SetPressedNoSignal(_settings.IsBackgroundAudioOn);
    }

    private static void SetVolumeRange(HSlider slider)
    {
        slider.MaxValue = ClientSettings.MaxVolume;
        slider.TickCount = ClientSettings.MaxVolume + 1;
    }
}
