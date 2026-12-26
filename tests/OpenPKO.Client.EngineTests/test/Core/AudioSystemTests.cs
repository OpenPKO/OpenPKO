using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Chat;
using OpenPKO.Client.Features.MainMenu.Lists;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Core;

[TestSuite]
[RequireGodotRuntime]
public class AudioSystemTests
{
    private const string FirstTrack = "music/first.wav";

    private const string SecondTrack = "music/second.wav";

    private const string FirstSound = "music/sound/first.wav";

    private const string SecondSound = "music/sound/second.wav";

    private const int SoundLimit = 32;

    private const string ListRowScene = "res://Features/MainMenu/Lists/ConfirmListRow.tscn";

    private const string GuildListRowScene = "res://Features/Guild/GuildListRowView.tscn";

    private const string GuildMemberRowScene = "res://Features/Guild/GuildMemberRow.tscn";

    private const string NpcListRowScene = "res://Features/Maps/Views/NpcListRow.tscn";

    private const string ChoiceRowScene = "res://Features/NpcDialogs/ChoiceRow.tscn";

    private const string QuestRowScene = "res://Features/NpcDialogs/QuestRow.tscn";

    private const string RewardRowScene = "res://Features/Quests/RewardRow.tscn";

    private const string LaunchListRowScene = "res://Features/Ships/LaunchListRow.tscn";

    private const string CharacterAreaScene = "res://Features/Lobby/Create/Widgets/CharacterArea.tscn";

    private const string EmoticonCellKind = "EmoticonCell";

    private static readonly Rect2 ListItemBox = new(20, 20, 300, 40);

    private const double FadeSeconds = 1;

    private const double FadeTolerance = 0.15;

    private const double WaitLimitSeconds = 5;

    private SceneTree _tree = null!;

    private string _folder = null!;

    private AudioSystem _audio = null!;

    private readonly List<Node> _addedNodes = [];

    [BeforeTest]
    public void CreateContentFolder()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _folder = Directory.CreateTempSubdirectory().FullName;

        WriteWave(FirstTrack);
        WriteWave(SecondTrack);
        WriteWave(FirstSound);
        WriteWave(SecondSound);
    }

    [AfterTest]
    public void RemoveContentFolder()
    {
        if (IsInstanceValid(_audio))
        {
            _audio.Notification((int)Node.NotificationApplicationFocusIn);
            _audio.Free();
        }

        foreach (var node in _addedNodes.Where(IsInstanceValid))
        {
            node.Free();
        }

        _addedNodes.Clear();

        Directory.Delete(_folder, recursive: true);
    }

    [TestCase]
    public void The_bus_volumes_come_from_the_settings()
    {
        var settings = CreateSettings();
        settings.ChangeSoundVolume(ClientSettings.MaxVolume);

        StartAudio(settings);

        AssertThat(_audio.SoundBusVolume).IsEqualApprox(1f, 0.001f);
        AssertThat(_audio.MusicBusVolume).IsGreater(0f).IsLess(1f);
    }

    [TestCase]
    public void Volume_0_silences_its_bus()
    {
        var settings = CreateSettings();
        settings.ChangeMusicVolume(0);

        StartAudio(settings);

        AssertThat(_audio.MusicBusVolume).IsEqual(0f);
    }

    [TestCase]
    public void The_volume_curve_gives_even_loudness_steps()
    {
        var settings = CreateSettings();
        StartAudio(settings);

        settings.ChangeMusicVolume(5);
        settings.ChangeSoundVolume(1);

        AssertThat(_audio.MusicBusVolume).IsEqualApprox(0.315f, 0.001f);
        AssertThat(_audio.SoundBusVolume).IsEqualApprox(0.0215f, 0.0005f);
    }

    [TestCase]
    public void A_volume_change_applies_at_once()
    {
        var settings = CreateSettings();
        StartAudio(settings);

        settings.ChangeMusicVolume(ClientSettings.MaxVolume);
        settings.ChangeSoundVolume(0);

        AssertThat(_audio.MusicBusVolume).IsEqualApprox(1f, 0.001f);
        AssertThat(_audio.SoundBusVolume).IsEqual(0f);
    }

    [TestCase]
    public async Task A_volume_change_during_a_fade_applies_at_once_and_the_fade_goes_on()
    {
        var settings = CreateSettings();
        StartAudio(settings);
        _audio.PlayMusic(FirstTrack);
        await WaitUntil(() => _audio.MusicFadeVolume >= 0.5f);

        settings.ChangeMusicVolume(ClientSettings.MaxVolume);

        AssertThat(_audio.MusicBusVolume).IsEqualApprox(1f, 0.001f);
        AssertThat(_audio.MusicFade).IsEqual(MusicFade.FadingIn);
        AssertThat(_audio.MusicFadeVolume).IsGreaterEqual(0.5f).IsLess(1f);

        await WaitUntil(() => _audio.MusicFade == MusicFade.None);

        AssertThat(_audio.MusicBusVolume).IsEqualApprox(1f, 0.001f);
        AssertThat(_audio.MusicFadeVolume).IsEqual(1f);
    }

    [TestCase]
    public async Task Music_and_sounds_play_on_after_a_focus_loss()
    {
        await StartFirstTrack();

        _tree.Root.PropagateNotification((int)Node.NotificationApplicationFocusOut);
        _audio.PlaySound(FirstSound);

        AssertThat(IsMasterBusMuted()).IsFalse();
        AssertThat(_audio.MusicTrack).IsEqual(FirstTrack);
        AssertThat(_audio.PlayingSounds).ContainsExactly(FirstSound);

        _tree.Root.PropagateNotification((int)Node.NotificationApplicationFocusIn);
    }

    [TestCase]
    public async Task With_background_audio_off_a_focus_loss_mutes_all_audio_and_the_music_goes_on()
    {
        var settings = CreateSettings();
        settings.ChangeBackgroundAudio(false);
        await StartFirstTrack(settings);

        AssertThat(IsMasterBusMuted()).IsFalse();

        _audio.Notification((int)Node.NotificationApplicationFocusOut);

        AssertThat(IsMasterBusMuted()).IsTrue();
        AssertThat(_audio.MusicTrack).IsEqual(FirstTrack);

        _audio.Notification((int)Node.NotificationApplicationFocusIn);

        AssertThat(IsMasterBusMuted()).IsFalse();
    }

    [TestCase]
    public void With_background_audio_off_a_sound_after_a_focus_loss_is_lost()
    {
        var settings = CreateSettings();
        settings.ChangeBackgroundAudio(false);
        StartAudio(settings);

        _audio.Notification((int)Node.NotificationApplicationFocusOut);
        _audio.PlaySound(FirstSound);
        _audio.Notification((int)Node.NotificationApplicationFocusIn);

        AssertThat(_audio.PlayingSounds).IsEmpty();

        _audio.PlaySound(FirstSound);

        AssertThat(_audio.PlayingSounds).ContainsExactly(FirstSound);
    }

    [TestCase]
    public void A_background_audio_change_with_no_focus_applies_at_once()
    {
        var settings = CreateSettings();
        StartAudio(settings);
        _audio.Notification((int)Node.NotificationApplicationFocusOut);

        settings.ChangeBackgroundAudio(false);

        AssertThat(IsMasterBusMuted()).IsTrue();

        settings.ChangeBackgroundAudio(true);

        AssertThat(IsMasterBusMuted()).IsFalse();
    }

    [TestCase]
    public async Task The_first_track_fades_in_over_1_s()
    {
        StartAudio();

        _audio.PlayMusic(FirstTrack);

        AssertThat(_audio.MusicTrack).IsEqual(FirstTrack);
        AssertThat(_audio.MusicFade).IsEqual(MusicFade.FadingIn);

        var fadeIn = await WaitUntil(() => _audio.MusicFade == MusicFade.None);

        AssertThat(fadeIn).IsBetween(FadeSeconds - FadeTolerance, FadeSeconds + FadeTolerance);
        AssertThat(_audio.MusicTrack).IsEqual(FirstTrack);
    }

    [TestCase]
    public async Task A_track_change_fades_the_old_track_out_in_1_s_then_the_new_track_in_over_1_s()
    {
        await StartFirstTrack();

        _audio.PlayMusic(SecondTrack);

        AssertThat(_audio.MusicTrack).IsEqual(FirstTrack);
        AssertThat(_audio.RequestedMusicTrack).IsEqual(SecondTrack);
        AssertThat(_audio.MusicFade).IsEqual(MusicFade.FadingOut);

        var fadeOut = await WaitUntil(() => _audio.MusicTrack == SecondTrack);

        AssertThat(fadeOut).IsBetween(FadeSeconds - FadeTolerance, FadeSeconds + FadeTolerance);
        AssertThat(_audio.MusicFade).IsEqual(MusicFade.FadingIn);

        var fadeIn = await WaitUntil(() => _audio.MusicFade == MusicFade.None);

        AssertThat(fadeIn).IsBetween(FadeSeconds - FadeTolerance, FadeSeconds + FadeTolerance);
    }

    [TestCase]
    public async Task A_request_for_the_track_that_plays_does_nothing()
    {
        await StartFirstTrack();

        _audio.PlayMusic(FirstTrack);
        await WaitFrames(3);

        AssertThat(_audio.MusicTrack).IsEqual(FirstTrack);
        AssertThat(_audio.MusicFade).IsEqual(MusicFade.None);
        AssertThat(_audio.MusicFadeVolume).IsEqual(1f);
    }

    [TestCase]
    public async Task A_request_with_no_track_fades_to_silence()
    {
        await StartFirstTrack();

        _audio.PlayMusic(null);

        AssertThat(_audio.MusicFade).IsEqual(MusicFade.FadingOut);

        var fadeOut = await WaitUntil(() => _audio.MusicTrack == null);

        AssertThat(fadeOut).IsBetween(FadeSeconds - FadeTolerance, FadeSeconds + FadeTolerance);
        AssertThat(_audio.MusicFade).IsEqual(MusicFade.None);
        AssertThat(_audio.MusicFadeVolume).IsEqual(0f);
    }

    [TestCase]
    public async Task A_stop_is_immediate()
    {
        await StartFirstTrack();

        _audio.StopMusic();

        AssertThat(_audio.MusicTrack).IsNull();
        AssertThat(_audio.RequestedMusicTrack).IsNull();
        AssertThat(_audio.MusicFade).IsEqual(MusicFade.None);
        AssertThat(_audio.MusicFadeVolume).IsEqual(0f);
    }

    [TestCase]
    public void An_ogg_track_loads_from_the_content_root()
    {
        using var log = new CaptureLog();

        _audio = new AudioSystem();
        _audio.Setup(TestContent.ServerContent.ContentRoot, CreateSettings());
        _tree.Root.AddChild(_audio);

        _audio.PlayMusic(AudioSystem.LoginTrack);

        AssertThat(_audio.MusicTrack).OverrideFailureMessage($"warnings: {string.Join("\n", log.Warnings)}")
            .IsEqual(AudioSystem.LoginTrack);
    }

    [TestCase]
    public void A_track_in_a_format_with_no_loader_logs_a_warning_and_stays_silent()
    {
        using var log = new CaptureLog();

        File.WriteAllBytes(Path.Combine(_folder, "music", "third.mp3"), [1, 2, 3]);
        StartAudio();

        _audio.PlayMusic("music/third.mp3");

        AssertThat(_audio.MusicTrack).IsNull();
        AssertThat(log.Warnings).Contains("music/third.mp3 is not an .ogg or a .wav file");
    }

    [TestCase]
    public void A_missing_track_logs_a_warning_and_stays_silent()
    {
        using var log = new CaptureLog();

        StartAudio();

        _audio.PlayMusic("music/missing.ogg");

        AssertThat(_audio.MusicTrack).IsNull();
        AssertThat(log.Warnings).Contains("no audio file at music/missing.ogg");
    }

    [TestCase]
    public void A_sound_plays_one_time()
    {
        StartAudio();

        _audio.PlaySound(FirstSound);

        AssertThat(_audio.PlayingSounds).ContainsExactly(FirstSound);
    }

    [TestCase]
    public void The_same_sound_plays_over_itself()
    {
        StartAudio();

        _audio.PlaySound(FirstSound);
        _audio.PlaySound(FirstSound);

        AssertThat(_audio.PlayingSounds).ContainsExactly(FirstSound, FirstSound);
    }

    [TestCase]
    public void A_new_sound_is_dropped_when_32_sounds_play()
    {
        StartAudio();

        for (var i = 0; i < SoundLimit; i++)
        {
            _audio.PlaySound(FirstSound);
        }

        _audio.PlaySound(SecondSound);

        AssertThat(_audio.PlayingSounds.Count).IsEqual(SoundLimit);
        AssertThat(_audio.PlayingSounds).NotContains(SecondSound);
    }

    [TestCase]
    public async Task A_sound_that_ends_makes_room_for_a_new_sound()
    {
        StartAudio();

        for (var i = 0; i < SoundLimit; i++)
        {
            _audio.PlaySound(FirstSound);
        }

        await WaitUntil(() => _audio.PlayingSounds.Count == 0);

        _audio.PlaySound(SecondSound);

        AssertThat(_audio.PlayingSounds).ContainsExactly(SecondSound);
    }

    [TestCase]
    public void A_missing_sound_logs_a_warning_and_plays_nothing()
    {
        using var log = new CaptureLog();

        StartAudio();

        _audio.PlaySound("music/sound/missing.wav");

        AssertThat(_audio.PlayingSounds).IsEmpty();
        AssertThat(log.Warnings).Contains("no audio file at music/sound/missing.wav");
    }

    [TestCase]
    public void A_sound_with_no_path_plays_nothing()
    {
        StartAudio();

        _audio.PlaySound(null);

        AssertThat(_audio.PlayingSounds).IsEmpty();
    }

    [TestCase]
    public void A_click_on_a_button_plays_the_click()
    {
        WriteWave(AudioSystem.ClickSound);
        StartAudio();

        var button = AddToTree(new Button());

        button.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_audio.PlayingSounds).ContainsExactly(AudioSystem.ClickSound);
    }

    [TestCase]
    public void A_button_that_was_in_the_tree_before_the_audio_plays_the_click()
    {
        WriteWave(AudioSystem.ClickSound);

        var button = AddToTree(new Button());

        StartAudio();

        button.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_audio.PlayingSounds).ContainsExactly(AudioSystem.ClickSound);
    }

    [TestCase]
    public void A_button_that_moves_in_the_tree_plays_one_click()
    {
        WriteWave(AudioSystem.ClickSound);
        StartAudio();

        var button = AddToTree(new Button());
        var parent = AddToTree(new Control());

        button.Reparent(parent);
        button.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_audio.PlayingSounds).ContainsExactly(AudioSystem.ClickSound);
    }

    [TestCase]
    public void A_check_box_plays_no_click()
    {
        WriteWave(AudioSystem.ClickSound);
        StartAudio();

        var checkBox = AddToTree(new CheckBox());

        checkBox.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_audio.PlayingSounds).IsEmpty();
    }

    [TestCase(ListRowScene)]
    [TestCase(GuildListRowScene)]
    [TestCase(GuildMemberRowScene)]
    [TestCase(NpcListRowScene)]
    [TestCase(ChoiceRowScene)]
    [TestCase(QuestRowScene)]
    [TestCase(RewardRowScene)]
    [TestCase(LaunchListRowScene)]
    [TestCase(CharacterAreaScene)]
    [TestCase(EmoticonCellKind)]
    public async Task A_press_on_a_list_item_does_its_action_and_plays_no_click(string kind)
    {
        WriteWave(AudioSystem.ClickSound);
        StartAudio();

        var listItem = AddListItem(kind);
        var presses = 0;

        listItem.Item.Pressed += () => presses++;
        listItem.Root.Position = ListItemBox.Position;
        listItem.Root.Size = ListItemBox.Size;

        await WaitFrames(1);

        Click(ListItemBox.GetCenter());

        AssertThat(presses).IsEqual(1);
        AssertThat(_audio.PlayingSounds).IsEmpty();
    }

    private ListItem AddListItem(string kind)
    {
        if (kind == EmoticonCellKind)
        {
            var cell = AddToTree(new EmoticonCell());

            return new ListItem(cell, cell);
        }

        var root = AddToTree(GD.Load<PackedScene>(kind).Instantiate<Control>());

        return new ListItem(root, root is ConfirmListRow confirmRow ? confirmRow.Row : (BaseButton)root);
    }

    private void Click(Vector2 point)
    {
        _tree.Root.PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);

        foreach (var isPressed in new[] { true, false })
        {
            _tree.Root.PushInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = isPressed, Position = point, GlobalPosition = point
            }, true);
        }
    }

    private T AddToTree<T>(T node) where T : Node
    {
        _addedNodes.Add(node);
        _tree.Root.AddChild(node);

        return node;
    }

    private void StartAudio(ClientSettings? settings = null)
    {
        _audio = new AudioSystem();
        _audio.Setup(new ContentRoot(_folder), settings ?? CreateSettings());
        _tree.Root.AddChild(_audio);
    }

    private async Task StartFirstTrack(ClientSettings? settings = null)
    {
        StartAudio(settings);

        _audio.PlayMusic(FirstTrack);

        await WaitUntil(() => _audio.MusicFade == MusicFade.None);
    }

    private static bool IsMasterBusMuted()
    {
        return AudioServer.IsBusMute(AudioServer.GetBusIndex("Master"));
    }

    private static ClientSettings CreateSettings()
    {
        return new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
    }

    private async Task<double> WaitUntil(Func<bool> condition)
    {
        var elapsed = 0.0;

        while (!condition())
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);

            elapsed += _tree.Root.GetProcessDeltaTime();

            if (elapsed > WaitLimitSeconds)
            {
                throw new TimeoutException($"the audio did not reach the state in {WaitLimitSeconds} s");
            }
        }

        return elapsed;
    }

    private async Task WaitFrames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private void WriteWave(string contentPath)
    {
        const int sampleRate = 22050;
        const int sampleCount = sampleRate / 10;

        var path = Path.Combine(_folder, contentPath);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var writer = new BinaryWriter(File.Create(path));

        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + (sampleCount * 2));
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((ushort)1);
        writer.Write((ushort)1);
        writer.Write(sampleRate);
        writer.Write(sampleRate * 2);
        writer.Write((ushort)2);
        writer.Write((ushort)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(sampleCount * 2);

        for (var i = 0; i < sampleCount; i++)
        {
            writer.Write((short)(Math.Sin(i * 0.1) * short.MaxValue / 4));
        }
    }

    private static bool IsInstanceValid(GodotObject? instance)
    {
        return instance != null && GodotObject.IsInstanceValid(instance);
    }

    private record ListItem(Control Root, BaseButton Item);
}
