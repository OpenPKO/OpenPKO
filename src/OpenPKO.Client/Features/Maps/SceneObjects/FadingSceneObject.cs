using System.Linq;
using Godot;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps.SceneObjects;

public class FadingSceneObject
{
    private const double FadeSeconds = 1.4;

    private const float BoxHalfSize = 0.5f;

    private readonly Node3D _instance;
    private readonly Transform3D[] _boxSpaces;
    private readonly GeometryInstance3D[] _fadedMeshes;
    private readonly GeometryInstance3D.ShadowCastingSetting[] _fadedShadows;
    private readonly GeometryInstance3D[] _litShells;
    private readonly float _minOpacity;
    private readonly OrderedMaterials[] _orderedMaterials;

    private float _opacity = 1f;
    private bool _usesOrderedMaterials;

    private FadingSceneObject(Node3D instance, Transform3D[] boxSpaces, GeometryInstance3D[] fadedMeshes,
        float minOpacity)
    {
        _instance = instance;
        _boxSpaces = boxSpaces;
        _fadedMeshes = fadedMeshes;
        _fadedShadows = fadedMeshes.Select(mesh => mesh.CastShadow).ToArray();
        _litShells = fadedMeshes.SelectMany(mesh => mesh.GetChildren().OfType<GeometryInstance3D>()).ToArray();
        _minOpacity = minOpacity;
        _orderedMaterials = fadedMeshes.OfType<MeshInstance3D>()
            .Select(mesh => new OrderedMaterials(mesh, CreateOrderedMaterials(mesh)))
            .ToArray();
    }

    public static FadingSceneObject? Create(Node3D instance, SceneObjectFade fade)
    {
        var toInstance = instance.GlobalTransform.AffineInverse();
        var boxSpaces = instance.FindChildren(Naming.BoundingBoxPattern, nameof(Node3D), owned: false)
            .Cast<Node3D>()
            .Select(box => (toInstance * box.GlobalTransform).AffineInverse())
            .ToArray();
        var fadedMeshes = fade.MeshIndices
            .Select(index => instance.FindChild(Naming.Geometry((uint)index), owned: false))
            .OfType<GeometryInstance3D>()
            .ToArray();

        return boxSpaces.Length > 0 && fadedMeshes.Length > 0
            ? new FadingSceneObject(instance, boxSpaces, fadedMeshes, fade.MinOpacity)
            : null;
    }

    public void Update(Vector3 characterPosition, double delta)
    {
        var target = IsAbove(characterPosition) ? _minOpacity : 1f;

        if (_opacity == target)
        {
            return;
        }

        _opacity = Mathf.MoveToward(_opacity, target, (float)(delta / FadeSeconds));
        ApplyOpacity();
    }

    private bool IsAbove(Vector3 characterPosition)
    {
        var toInstance = _instance.GlobalTransform.AffineInverse();
        var position = toInstance * characterPosition;
        var down = toInstance.Basis * Vector3.Down;

        return _boxSpaces.Any(space => CrossesUnitBox(space * position, space.Basis * down));
    }

    private static bool CrossesUnitBox(Vector3 point, Vector3 direction)
    {
        var near = float.NegativeInfinity;
        var far = float.PositiveInfinity;

        for (var axis = 0; axis < 3; axis++)
        {
            if (Mathf.IsZeroApprox(direction[axis]))
            {
                if (Mathf.Abs(point[axis]) > BoxHalfSize)
                {
                    return false;
                }

                continue;
            }

            var entry = (-BoxHalfSize - point[axis]) / direction[axis];
            var exit = (BoxHalfSize - point[axis]) / direction[axis];

            near = Mathf.Max(near, Mathf.Min(entry, exit));
            far = Mathf.Min(far, Mathf.Max(entry, exit));
        }

        return near <= far;
    }

    private static Material?[] CreateOrderedMaterials(MeshInstance3D mesh)
    {
        return Enumerable.Range(0, mesh.Mesh?.GetSurfaceCount() ?? 0)
            .Select(surface => mesh.GetActiveMaterial(surface) is { } material ? WithPriority(material, surface) : null)
            .ToArray();
    }

    private static Material WithPriority(Material material, int priority)
    {
        var ordered = (Material)material.Duplicate();

        ordered.RenderPriority = priority;

        return ordered;
    }

    private void UseOrderedMaterials(bool isFading)
    {
        if (_usesOrderedMaterials == isFading)
        {
            return;
        }

        _usesOrderedMaterials = isFading;

        foreach (var ordered in _orderedMaterials)
        {
            for (var surface = 0; surface < ordered.Materials.Length; surface++)
            {
                ordered.Mesh.SetSurfaceOverrideMaterial(surface, isFading ? ordered.Materials[surface] : null);
            }
        }
    }

    private void ApplyOpacity()
    {
        var transparency = 1f - _opacity;

        UseOrderedMaterials(_opacity < 1f);

        for (var index = 0; index < _fadedMeshes.Length; index++)
        {
            _fadedMeshes[index].Transparency = transparency;
            HideAtFullFade(_fadedMeshes[index], _fadedShadows[index]);
        }

        foreach (var litShell in _litShells)
        {
            litShell.Transparency = transparency;
        }
    }

    private void HideAtFullFade(GeometryInstance3D mesh, GeometryInstance3D.ShadowCastingSetting shadow)
    {
        var isHidden = _opacity <= 0f;

        if (shadow == GeometryInstance3D.ShadowCastingSetting.Off)
        {
            mesh.Visible = !isHidden;
        }
        else
        {
            mesh.CastShadow = isHidden ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : shadow;
        }
    }

    private record OrderedMaterials(MeshInstance3D Mesh, Material?[] Materials);
}
