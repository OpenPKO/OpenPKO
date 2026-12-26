using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Rendering.Lights;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps.SceneObjects;

public class SceneObjectFactory(SceneObjectTable sceneObjectTable, ModelFactory modelFactory)
{
    private const float LampColorScale = 0.7f;

    private readonly Dictionary<int, Aabb> _postureBounds = new Dictionary<int, Aabb>();

    public Node3D? Instantiate(int id)
    {
        if (sceneObjectTable.TryGetById(id, out var entry) && entry is PointLightEntry pointLight)
        {
            return SceneLight.Create(pointLight, LampColorScale);
        }

        return entry is { Kind: not SceneObjectKind.Posture } && TryFindModelPath(id, out var modelPath)
            ? modelFactory.InstantiateSceneObject(modelPath)
            : null;
    }

    public SceneObjectFade? FindFade(int id)
    {
        return sceneObjectTable.TryGetById(id, out var entry) && entry is FadeEntry fadeEntry ? fadeEntry.Fade : null;
    }

    public bool TryMeasurePosture(int id, [NotNullWhen(true)] out PostureEntry? posture, out Aabb bounds)
    {
        posture = sceneObjectTable.TryGetById(id, out var entry) ? entry as PostureEntry : null;
        bounds = default;

        if (posture == null)
        {
            return false;
        }

        if (_postureBounds.TryGetValue(id, out bounds))
        {
            return true;
        }

        if (modelFactory.InstantiateSceneObject(posture.ModelPath) is not { } model)
        {
            return false;
        }

        bounds = NodeBounds.Measure(model, Transform3D.Identity) ?? default;
        _postureBounds[id] = bounds;
        model.Free();

        return true;
    }

    public Task Import(int id, CancellationToken cancellationToken)
    {
        return TryFindModelPath(id, out var modelPath)
            ? modelFactory.ImportSceneObject(modelPath, ImportLevel.Needed, cancellationToken)
            : Task.CompletedTask;
    }

    public Task WarmModelCache(int id, CancellationToken cancellationToken)
    {
        return TryFindModelPath(id, out var modelPath)
            ? modelFactory.WarmCacheSceneObject(modelPath, cancellationToken)
            : Task.CompletedTask;
    }

    public void RemoveModelsExcept(IEnumerable<int> ids)
    {
        modelFactory.RemoveSceneObjectsExcept(ids
            .Select(id => TryFindModelPath(id, out var modelPath) ? modelPath : null)
            .OfType<string>()
            .ToHashSet());
    }

    private bool TryFindModelPath(int id, [NotNullWhen(true)] out string? modelPath)
    {
        modelPath = null;

        if (!sceneObjectTable.TryGetById(id, out var entry)
            || entry.Kind is not (SceneObjectKind.Model or SceneObjectKind.Posture)
            || string.IsNullOrEmpty(entry.ModelPath))
        {
            return false;
        }

        modelPath = entry.ModelPath;

        return true;
    }
}
