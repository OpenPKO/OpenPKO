using System;
using Godot;
using Top.Client.Core;

namespace Top.Client.Tools.Debug.Audio;

public partial class VolumePanel : VBoxContainer
{
    private ClientSettings _settings = null!;

    public void Setup(ClientSettings settings)
    {
        _settings = settings;
    }

    public override void _Ready()
    {
        AddSlider("Music", _settings.MusicVolume, _settings.ChangeMusicVolume);
        AddSlider("Sound", _settings.SoundVolume, _settings.ChangeSoundVolume);
    }

    private void AddSlider(string text, int volume, Action<int> changeVolume)
    {
        var slider = new HSlider
        {
            MinValue = 0,
            MaxValue = ClientSettings.MaxVolume,
            Step = 1,
            TickCount = ClientSettings.MaxVolume + 1,
            TicksOnBorders = true,
            Value = volume,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };

        slider.ValueChanged += value => changeVolume((int)value);

        AddChild(new Label { Text = text });
        AddChild(slider);
    }
}
