using System;
using System.IO;
using Godot;
using Top.Client.Core;

namespace Top.Client.EngineTests.Test;

public static class TestAudioSystem
{
    private static readonly Lazy<AudioSystem> SharedAudio = new Lazy<AudioSystem>(Create);

    public static AudioSystem Shared => SharedAudio.Value;

    public static AudioSystem Create()
    {
        var audio = new AudioSystem();

        audio.Setup(TestContent.ServerContent.ContentRoot,
            new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())));

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(audio);

        return audio;
    }
}
