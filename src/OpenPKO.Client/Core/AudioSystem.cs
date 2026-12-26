using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenPKO.Logging;

namespace OpenPKO.Client.Core;

public partial class AudioSystem : Node
{
    public const string LoginTrack = "music/01.ogg";

    public const string ClickSound = "music/sound/pc/06.wav";

    public const string LevelUpSound = "music/sound/pc/01.wav";

    public const string PotionSound = "music/sound/pc/03.wav";

    public const string ItemPickOrThrowSound = "music/sound/pc/11.wav";

    public const string BagChangeSound = "music/sound/pc/02.wav";

    private const int SoundLimit = 32;

    private const double FadeSeconds = 1;

    private const string OggExtension = ".ogg";

    private const string WaveExtension = ".wav";

    private const int ForwardLoopImportMode = 2;

    private const int LoopEndAtStreamEnd = -1;

    private const float LoudnessExponent = 0.6f;

    private static readonly StringName MasterBusName = "Master";

    private static readonly StringName MusicBusName = "Music";

    private static readonly StringName SoundBusName = "Sound";

    private ContentRoot _contentRoot = null!;

    private ClientSettings _settings = null!;

    private AudioStreamPlayer _musicPlayer = null!;

    private readonly List<SoundPlayer> _soundPlayers = [];

    private readonly Dictionary<string, AudioStream?> _sounds = [];

    private int _musicBus;

    private int _soundBus;

    private bool _isFocused = true;

    public string? MusicTrack { get; private set; }

    public string? RequestedMusicTrack { get; private set; }

    public MusicFade MusicFade { get; private set; }

    public float MusicFadeVolume { get; private set; }

    public bool IsMuted => !_isFocused && !_settings.IsBackgroundAudioOn;

    public float MusicBusVolume => AudioServer.GetBusVolumeLinear(_musicBus);

    public float SoundBusVolume => AudioServer.GetBusVolumeLinear(_soundBus);

    public IReadOnlyList<string> PlayingSounds => _soundPlayers
        .Where(player => player.Player.Playing)
        .Select(player => player.Path!)
        .ToList();

    public void Setup(ContentRoot contentRoot, ClientSettings settings)
    {
        _contentRoot = contentRoot;
        _settings = settings;

        ProcessMode = ProcessModeEnum.Always;

        _musicBus = FindOrAddBus(MusicBusName);
        _soundBus = FindOrAddBus(SoundBusName);

        _musicPlayer = new AudioStreamPlayer { Bus = MusicBusName, VolumeLinear = 0 };

        AddChild(_musicPlayer);

        for (var i = 0; i < SoundLimit; i++)
        {
            var player = new AudioStreamPlayer { Bus = SoundBusName };

            _soundPlayers.Add(new SoundPlayer(player));

            AddChild(player);
        }
    }

    public void PlayMusic(string? path)
    {
        if (path == RequestedMusicTrack)
        {
            return;
        }

        RequestedMusicTrack = path;

        if (MusicFade == MusicFade.FadingOut)
        {
            return;
        }

        if (MusicTrack == null)
        {
            StartRequestedTrack();
        }
        else
        {
            MusicFade = MusicFade.FadingOut;
        }
    }

    public void StopMusic()
    {
        _musicPlayer.Stop();
        _musicPlayer.Stream = null;

        MusicTrack = null;
        RequestedMusicTrack = null;
        MusicFade = MusicFade.None;

        ChangeMusicFadeVolume(0);
    }

    public double PlaySound(string? path, float pitchScale = 1)
    {
        if (IsMuted || path == null || LoadSound(path) is not { } stream)
        {
            return 0;
        }

        var idlePlayer = _soundPlayers.FirstOrDefault(player => !player.Player.Playing);

        if (idlePlayer == null)
        {
            return 0;
        }

        idlePlayer.Path = path;
        idlePlayer.Player.Stream = stream;
        idlePlayer.Player.PitchScale = pitchScale;
        idlePlayer.Player.Play();

        return stream.GetLength() / pitchScale;
    }

    public override void _EnterTree()
    {
        ApplyVolumes();
        ApplyMute();

        _settings.VolumesChanged += ApplyVolumes;
        _settings.BackgroundAudioChanged += ApplyMute;

        var tree = GetTree();
        var connectClick = new Callable(this, MethodName.ConnectClick);

        if (!tree.IsConnected(SceneTree.SignalName.NodeAdded, connectClick))
        {
            tree.Connect(SceneTree.SignalName.NodeAdded, connectClick);
        }

        foreach (var node in tree.Root.FindChildren("*", owned: false))
        {
            ConnectClick(node);
        }
    }

    public override void _ExitTree()
    {
        _settings.VolumesChanged -= ApplyVolumes;
        _settings.BackgroundAudioChanged -= ApplyMute;

        GetTree().Disconnect(SceneTree.SignalName.NodeAdded, new Callable(this, MethodName.ConnectClick));
    }

    public override void _Notification(int what)
    {
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn)
        {
            _isFocused = what == NotificationApplicationFocusIn;

            ApplyMute();
        }
    }

    public override void _Process(double delta)
    {
        var step = (float)(delta / FadeSeconds);

        switch (MusicFade)
        {
            case MusicFade.FadingIn:
                ChangeMusicFadeVolume(Math.Min(MusicFadeVolume + step, 1));

                if (MusicFadeVolume >= 1)
                {
                    MusicFade = MusicFade.None;
                }

                break;

            case MusicFade.FadingOut:
                ChangeMusicFadeVolume(Math.Max(MusicFadeVolume - step, 0));

                if (MusicFadeVolume <= 0)
                {
                    StartRequestedTrack();
                }

                break;
        }
    }

    private void ApplyVolumes()
    {
        AudioServer.SetBusVolumeLinear(_musicBus, ToBusVolume(_settings.MusicVolume));
        AudioServer.SetBusVolumeLinear(_soundBus, ToBusVolume(_settings.SoundVolume));
    }

    private void ApplyMute()
    {
        AudioServer.SetBusMute(AudioServer.GetBusIndex(MasterBusName), IsMuted);
    }

    private void StartRequestedTrack()
    {
        _musicPlayer.Stop();
        _musicPlayer.Stream = null;

        MusicTrack = null;
        MusicFade = MusicFade.None;

        if (RequestedMusicTrack is not { } path || Load(path, loops: true) is not { } stream)
        {
            return;
        }

        _musicPlayer.Stream = stream;
        _musicPlayer.Play();

        MusicTrack = path;
        MusicFade = MusicFade.FadingIn;
    }

    private void ChangeMusicFadeVolume(float volume)
    {
        MusicFadeVolume = volume;

        _musicPlayer.VolumeLinear = volume;
    }

    private void ConnectClick(Node node)
    {
        if (node is not Button button || button is CheckBox)
        {
            return;
        }

        var playClick = new Callable(this, MethodName.PlayClick);

        if (!button.IsConnected(BaseButton.SignalName.Pressed, playClick))
        {
            button.Connect(BaseButton.SignalName.Pressed, playClick);
        }
    }

    private void PlayClick()
    {
        PlaySound(ClickSound);
    }

    private AudioStream? LoadSound(string path)
    {
        if (!_sounds.TryGetValue(path, out var stream))
        {
            stream = Load(path, loops: false);

            _sounds[path] = stream;
        }

        return stream;
    }

    private AudioStream? Load(string path, bool loops)
    {
        var extension = Path.GetExtension(path);

        if (!extension.Equals(OggExtension, StringComparison.OrdinalIgnoreCase)
            && !extension.Equals(WaveExtension, StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning($"{path} is not an {OggExtension} or a {WaveExtension} file");

            return null;
        }

        if (!_contentRoot.Source.Exists(path))
        {
            Log.Warning($"no audio file at {path}");

            return null;
        }

        var bytes = ReadBytes(path);
        AudioStream? stream = extension.Equals(OggExtension, StringComparison.OrdinalIgnoreCase)
            ? LoadOgg(bytes, loops)
            : LoadWave(bytes, loops);

        if (stream == null)
        {
            Log.Warning($"{path} did not load as audio");
        }

        return stream;
    }

    private byte[] ReadBytes(string path)
    {
        using var source = _contentRoot.Source.Open(path);
        using var memory = new MemoryStream();

        source.CopyTo(memory);

        return memory.ToArray();
    }

    private static AudioStreamOggVorbis? LoadOgg(byte[] bytes, bool loops)
    {
        var stream = AudioStreamOggVorbis.LoadFromBuffer(bytes);

        if (stream != null)
        {
            stream.Loop = loops;
        }

        return stream;
    }

    private static AudioStreamWav? LoadWave(byte[] bytes, bool loops)
    {
        var options = new Godot.Collections.Dictionary();

        if (loops)
        {
            options["edit/loop_mode"] = ForwardLoopImportMode;
            options["edit/loop_begin"] = 0;
            options["edit/loop_end"] = LoopEndAtStreamEnd;
        }

        return AudioStreamWav.LoadFromBuffer(bytes, options);
    }

    private static int FindOrAddBus(StringName name)
    {
        var index = AudioServer.GetBusIndex(name);

        if (index >= 0)
        {
            return index;
        }

        index = AudioServer.BusCount;

        AudioServer.AddBus();
        AudioServer.SetBusName(index, name);
        AudioServer.SetBusSend(index, MasterBusName);

        return index;
    }

    private static float ToBusVolume(int volume)
    {
        var share = (float)volume / ClientSettings.MaxVolume;

        return MathF.Pow(share, 1 / LoudnessExponent);
    }

    private class SoundPlayer(AudioStreamPlayer player)
    {
        public AudioStreamPlayer Player { get; } = player;

        public string? Path { get; set; }
    }
}
