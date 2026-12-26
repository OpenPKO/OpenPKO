using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.Maps.SceneObjects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Tools.Debug.Crowd;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Logging;

namespace OpenPKO.Client.Tools.Debug.Models;

public partial class ModelCacheMeasurement : Node
{
    private const double BytesPerMegabyte = 1_000_000;

    private const int SettleFrames = 10;

    private const string MapName = "garner";

    private const string EffectModelFolder = "models/effect";

    private ServerContent _content = null!;

    private readonly List<double> _frames = [];

    private readonly List<double> _mainThread = [];

    private long _lastFrame;

    private TimeSpan _lastMainThread;

    private bool _isRecording;

    public static ModelCacheMeasurement Create(ServerContent content)
    {
        return new ModelCacheMeasurement
        {
            Name = nameof(ModelCacheMeasurement),
            ProcessPriority = int.MinValue,
            _content = content,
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
        var mapObjects = await ListMapObjects();
        var effectModels = ListEffectModels();
        var filesBefore = CountFiles("scenes");

        Log.Info($"model cache measurement: {mapObjects.ModelPaths.Count} {MapName} map objects, "
             + $"{effectModels.Count} effect models, {parts.Count} part and item files for {rigs.Count} rigs, "
             + $"{filesBefore} scene files in the cache before, debug build {OS.IsDebugBuild()}, cache load requests "
             + ProjectSettings.GetSetting(ModelFactory.CacheLoadRequestsSetting, "default"));

        await MeasureLoad($"{MapName} map objects",
            () => Task.WhenAll(mapObjects.ModelIds.Select(id =>
                mapObjects.Factory.Import(id, CancellationToken.None))));
        await MeasureLoad("effect models", () => Task.WhenAll(effectModels.Select(path =>
            factory.Import(path, ImportLevel.Preload, CancellationToken.None))));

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

        var mapObjectsFromCache = CountFromCache(mapObjects.ModelPaths, factory.InstantiateSceneObject);
        var effectModelsFromCache = CountFromCache(effectModels, factory.Instantiate);
        var fromCache = CountFromCache(parts, part => factory.InstantiateBaked(part.Path, part.RigPath));

        Log.Info($"model cache measurement: from the cache {mapObjectsFromCache} of {mapObjects.ModelPaths.Count} "
             + $"map objects, {effectModelsFromCache} of {effectModels.Count} effect models, "
             + $"{fromCache} of {parts.Count} part and item models, "
             + $"{CountFiles("scenes") - filesBefore} new scene files; on disk "
             + string.Join(", ", new[] { "scenes", "textures", "shaders", "bakes" }
                 .Select(kind => $"{kind} {FormatMegabytes(MeasureFolder(kind))}")));
    }

    private async Task MeasureLoad(string title, Func<Task> load)
    {
        await WaitFrames(SettleFrames);
        StartRecording();

        var started = Stopwatch.GetTimestamp();

        await load();

        _isRecording = false;

        ShowFrames($"load of {title} {Stopwatch.GetElapsedTime(started).TotalMilliseconds:0} ms");
    }

    private static int CountFromCache<T>(IEnumerable<T> models, Func<T, Node3D?> instantiate)
    {
        return models.Count(entry =>
        {
            var model = instantiate(entry);
            var isCached = model?.SceneFilePath.Length > 0;

            model?.Free();

            return isCached;
        });
    }

    private async Task<MapObjects> ListMapObjects()
    {
        var tables = _content.TableReader;
        var source = _content.ContentRoot.Source;
        var sceneObjects = await tables.ReadSceneObjects();
        var mapEntry = new MapLookup(await tables.ReadMaps(), source).FindByName(MapName);
        using var mapFile = await new MapReader(source).Open(mapEntry.MapPath);
        var modelPaths = mapFile.ModelIds
            .Select(id => sceneObjects.TryGetById(id, out var entry) ? entry : null)
            .Where(entry => entry is { Kind: SceneObjectKind.Model } && !string.IsNullOrEmpty(entry.ModelPath))
            .Select(entry => entry!.ModelPath)
            .Distinct()
            .ToList();

        return new MapObjects(mapFile.ModelIds, new SceneObjectFactory(sceneObjects, _content.ModelFactory),
            modelPaths);
    }

    private List<string> ListEffectModels()
    {
        var folder = Path.Combine(_content.ContentRoot.Folder, EffectModelFolder);

        return Directory.EnumerateFiles(folder, "*.glb")
            .Select(file => $"{EffectModelFolder}/{Path.GetFileName(file)}")
            .Order()
            .ToList();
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
        var folder = _content.ModelFactory.CacheFolder
                     ?? throw new InvalidOperationException("the model factory has no model cache");

        return Path.Combine(ProjectSettings.GlobalizePath(folder), kind);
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

    private record MapObjects(IReadOnlyList<int> ModelIds, SceneObjectFactory Factory, List<string> ModelPaths);
}
