using System.IO;
using System.Linq;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Tools.Debug.Audio;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Tools.Debug.Audio;

[TestSuite]
[RequireGodotRuntime]
public class VolumePanelTests
{
    private ClientSettings _settings = null!;

    private VolumePanel _panel = null!;

    [BeforeTest]
    public void CreatePanel()
    {
        _settings = new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        _settings.ChangeMusicVolume(3);
        _settings.ChangeSoundVolume(7);

        _panel = new VolumePanel();
        _panel.Setup(_settings);

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_panel);
    }

    [AfterTest]
    public void RemovePanel()
    {
        _panel.Free();
    }

    [TestCase]
    public void The_sliders_go_from_0_to_10_and_show_the_saved_volumes()
    {
        var music = FindSlider("Music");
        var sound = FindSlider("Sound");

        AssertThat(music.MinValue).IsEqual(0);
        AssertThat(music.MaxValue).IsEqual(10);
        AssertThat(sound.MinValue).IsEqual(0);
        AssertThat(sound.MaxValue).IsEqual(10);
        AssertThat(music.Value).IsEqual(3);
        AssertThat(sound.Value).IsEqual(7);
    }

    [TestCase]
    public void A_slider_change_saves_the_volume()
    {
        FindSlider("Music").Value = 8;
        FindSlider("Sound").Value = 0;

        AssertThat(_settings.MusicVolume).IsEqual(8);
        AssertThat(_settings.SoundVolume).IsEqual(0);
    }

    private HSlider FindSlider(string labelText)
    {
        var label = _panel.GetChildren().OfType<Label>().Single(label => label.Text == labelText);

        return _panel.GetChild<HSlider>(label.GetIndex() + 1);
    }
}
