using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Top.Client.Rendering.Lights;
using Top.Client.Rendering.Models;
using Top.Contracts.Tables.World;

namespace Top.Client.Features.Maps.SceneObjects;

public class SceneObjectFactory(SceneObjectTable sceneObjectTable, ModelFactory modelFactory)
{
    private const float LampColorScale = 0.7f;

    public Node3D? Instantiate(int id)
    {
        if (sceneObjectTable.TryGetById(id, out var entry) && entry is PointLightEntry pointLight)
        {
            return SceneLight.Create(pointLight, LampColorScale);
        }

        return TryFindModelPath(id, out var modelPath) ? modelFactory.InstantiateSceneObject(modelPath) : null;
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
            || entry.Kind != SceneObjectKind.Model
            || string.IsNullOrEmpty(entry.ModelPath))
        {
            return false;
        }

        modelPath = entry.ModelPath;

        return true;
    }
}
