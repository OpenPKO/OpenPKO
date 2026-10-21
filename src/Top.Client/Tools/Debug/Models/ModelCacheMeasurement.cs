using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Top.Client.Core;
using Top.Client.Rendering.Models;
using Top.Client.Tools.Debug.Crowd;
using Top.Contracts.Tables.Characters.Bodies;
using Top.Contracts.Tables.Rigs;
using Top.Logging;

namespace Top.Client.Tools.Debug.Models;

public partial class ModelCacheMeasurement : Node
{
    private const double BytesPerMegabyte = 1_000_000;

    private const int SettleFrames = 10;

    private ServerContent _content = null!;

    private string _cacheFolder = null!;

    private readonly List<double> _frames = [];

    private readonly List<double> _mainThread = [];

    private long _lastFrame;

    private TimeSpan _lastMainThread;

    private bool _isRecording;

    public static ModelCacheMeasurement Create(ServerContent content, string cacheFolder)
    {
        return new ModelCacheMeasurement
        {
            Name = nameof(ModelCacheMeasurement),
            ProcessPriority = int.MinValue,
            _content = content,
            _cacheFolder = cacheFolder,
        };
    }

    public override void _Ready()
    {
        _ = Run();
    }

    public override void _Process(double delta)
    {
        if (!_isRecording)
        {
            return;
        }

        var now = Stopwatch.GetTimestamp();
        var mainThread = _content.ModelFactory.MainThreadTime;

        if (_lastFrame != 0)
        {
            _frames.Add(Stopwatch.GetElapsedTime(_lastFrame, now).TotalMilliseconds);
        }

        _lastFrame = now;
        _mainThread.Add((mainThread - _lastMainThread).TotalMilliseconds);
        _lastMainThread = mainThread;
    }

    private async Task Run()
    {
        var exitCode = 0;

        try
        {
            await Measure();
        }
        catch (Exception exception)
        {
            Log.Error("the model cache measurement broke", exception);
            exitCode = 1;
        }

        GetTree().Quit(exitCode);
    }

    private async Task Measure()
    {
        var factory = _content.ModelFactory;
        var partList = await ListParts();
        var rigs = partList.Rigs;
        var parts = partList.Parts;
        var filesBefore = CountFiles("scenes");

        Log.Info($"model cache measurement: {parts.Count} part and item files for {rigs.Count} rigs, "
             + $"{filesBefore} scene files in the cache before, debug build {OS.IsDebugBuild()}");

        await WaitFrames(SettleFrames);
        StartRecording();

        var started = Stopwatch.GetTimestamp();

        await Task.WhenAll(rigs.Select(rig => factory.BakeRig(rig, ImportLevel.Preload, CancellationToken.None)));

        var baked = Stopwatch.GetElapsedTime(started);

        await Task.WhenAll(parts.Select(part =>
            factory.ImportBaked(part.Path, part.RigPath, ImportLevel.Preload, CancellationToken.None)));

        var loaded = Stopwatch.GetElapsedTime(started);

        _isRecording = false;

        ShowFrames($"load of {rigs.Count} rig bakes {baked.TotalMilliseconds:0} ms, of all "
                   + $"{loaded.TotalMilliseconds:0} ms");

        var saveStarted = Stopwatch.GetTimestamp();

        StartRecording();
        await factory.WaitForCacheWrites();
        await WaitFrames(1);

        _isRecording = false;

        ShowFrames($"cache writes after the load {Stopwatch.GetElapsedTime(saveStarted).TotalMilliseconds:0} ms");

        var fromCache = parts.Count(part =>
        {
            var model = factory.InstantiateBaked(part.Path, part.RigPath);
            var isCached = model?.SceneFilePath.Length > 0;

            model?.Free();

            return isCached;
        });

        Log.Info($"model cache measurement: {fromCache} of {parts.Count} models from the cache, "
             + $"{CountFiles("scenes") - filesBefore} new scene files; on disk "
             + string.Join(", ", new[] { "scenes", "textures", "shaders", "bakes" }
                 .Select(kind => $"{kind} {FormatMegabytes(MeasureFolder(kind))}")));
    }

    private void StartRecording()
    {
        _frames.Clear();
        _mainThread.Clear();
        _lastFrame = 0;
        _lastMainThread = _content.ModelFactory.MainThreadTime;
        _isRecording = true;
    }

    private void ShowFrames(string title)
    {
        var frames = FrameStatistics.From(_frames);
        var mainThread = FrameStatistics.From(_mainThread);

        Log.Info($"model cache measurement: {title}, {_frames.Count} frames, frame median {frames.Median:0.0} ms, "
             + $"p99 {frames.Percentile99:0.0} ms, longest {frames.Longest:0.0} ms, over 33 ms {frames.SlowFrames}; "
             + $"main-thread import work {_mainThread.Sum():0} ms, median {mainThread.Median:0.0} ms, "
             + $"p99 {mainThread.Percentile99:0.0} ms, longest {mainThread.Longest:0.0} ms");
    }

    private async Task<PartList> ListParts()
    {
        var tables = _content.TableReader;
        var characters = await tables.ReadCharacters();
        var items = await tables.ReadItems();
        var rigTable = await tables.ReadRigs();
        var rigs = characters
            .Where(entry => entry is { StartingStats: not null, Body: PlayerBody })
            .Select(entry => entry.Body.RigId)
            .Distinct()
            .Select(rigId => rigTable.TryGetById(rigId, out var rig) ? rig : null)
            .OfType<RigEntry>()
            .ToList();
        var parts = rigs
            .SelectMany(rig => items
                .Select(item => item.ModelPathFor(rig.Id))
                .OfType<string>()
                .Where(path => path.Length > 0 && File.Exists(Path.Combine(_content.ContentRoot.Folder, path)))
                .Select(path => new PartFile(path, rig.SkeletonPath)))
            .DistinctBy(part => part.Path)
            .ToList();

        return new PartList(rigs, parts);
    }

    private string ToGlobal(string kind)
    {
        return Path.Combine(ProjectSettings.GlobalizePath(_cacheFolder), kind);
    }

    private int CountFiles(string kind)
    {
        return Directory.Exists(ToGlobal(kind)) ? Directory.GetFiles(ToGlobal(kind)).Length : 0;
    }

    private long MeasureFolder(string kind)
    {
        return Directory.Exists(ToGlobal(kind))
            ? Directory.EnumerateFiles(ToGlobal(kind)).Sum(file => new FileInfo(file).Length)
            : 0;
    }

    private static string FormatMegabytes(long bytes)
    {
        return $"{bytes / BytesPerMegabyte:0.0} MB";
    }

    private async Task WaitFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private record PartFile(string Path, string RigPath);

    private record PartList(List<RigEntry> Rigs, List<PartFile> Parts);
}
