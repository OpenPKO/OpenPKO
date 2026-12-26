using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Godot;
using OpenPKO.Client.Rendering.Models.Animations;
using OpenPKO.Client.Rendering.Models.Materials;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Contracts.Assets.Models;

namespace OpenPKO.Client.Rendering.Effects;

public static class EffectMesh
{
    private const float CylinderBottomV = 1f;

    private const float ConeBottomV = 1.5f;

    private const int FirstFrameRow = 1;

    private const int ChannelsPerUvTexel = 2;

    private static readonly Vector2[] QuadUv = [new(0, 1), new(0, 0), new(1, 0), new(1, 1)];

    private static readonly Vector2[] TriangleUv = [new(0, 1), new(0.5f, 0), new(1, 1)];

    private static readonly int[] QuadIndices = [0, 1, 2, 0, 2, 3];

    private static readonly int[] TriangleIndices = [0, 1, 2];

    private static readonly Aabb ShapeBounds = new Aabb(new Vector3(-1, 0, -1), new Vector3(2, 1, 2));

    private static readonly Dictionary<string, FlatMesh> FlatMeshes = new Dictionary<string, FlatMesh>
    {
        [BuiltInMesh.Triangle] = new FlatMesh([new(-0.5f, 0, 0), new(0, 0.5f, 0), new(0.5f, 0, 0)], TriangleUv,
            TriangleIndices),
        [BuiltInMesh.TrianglePlane] = new FlatMesh([new(-0.5f, 0, 0.5f), new(0, 0, -0.5f), new(0.5f, 0, 0.5f)],
            TriangleUv, TriangleIndices),
        [BuiltInMesh.Rect] = new FlatMesh([new(-0.5f, 0, 0), new(-0.5f, 1, 0), new(0.5f, 1, 0), new(0.5f, 0, 0)],
            QuadUv, QuadIndices),
        [BuiltInMesh.RectZ] = new FlatMesh([new(0, 0, 0), new(0, 1, 0), new(0, 1, 1), new(0, 0, 1)], QuadUv,
            QuadIndices),
        [BuiltInMesh.RectPlane] = new FlatMesh(
            [new(-0.5f, 0, -0.5f), new(-0.5f, 0, 0.5f), new(0.5f, 0, 0.5f), new(0.5f, 0, -0.5f)], QuadUv, QuadIndices),
    };

    private record FlatMesh(Vector3[] Vertices, Vector2[] Uv, int[] Indices);

    public static bool Contains(string name)
    {
        return FlatMeshes.ContainsKey(name) || BuiltInMesh.Shapes.Contains(name);
    }

    public static Aabb BoundsOf(string name)
    {
        if (!FlatMeshes.TryGetValue(name, out var mesh))
        {
            return ShapeBounds;
        }

        var bounds = new Aabb(mesh.Vertices[0], Vector3.Zero);

        foreach (var vertex in mesh.Vertices)
        {
            bounds = bounds.Expand(vertex);
        }

        return bounds;
    }

    public static LoadedMesh? Create(Node3D model, string contentPath)
    {
        var loop = SceneObjectBaker.BakeLoop(model, contentPath);

        if (model.FindChildren("*", nameof(MeshInstance3D), owned: false).FirstOrDefault()
            is not MeshInstance3D { Mesh: { } source } node)
        {
            return null;
        }

        var transform = Transform3D.Identity;

        for (var parent = (Node3D?)node; parent != null && parent != model; parent = parent.GetParentNode3D())
        {
            transform = parent.Transform * transform;
        }

        var mesh = new ArrayMesh();

        for (var surface = 0; surface < source.GetSurfaceCount(); surface++)
        {
            using var sourceArrays = source.SurfaceGetArrays(surface);
            using var arrays = new Godot.Collections.Array();

            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = transform * sourceArrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            arrays[(int)Mesh.ArrayType.TexUV] = sourceArrays[(int)Mesh.ArrayType.TexUV];
            arrays[(int)Mesh.ArrayType.Index] = sourceArrays[(int)Mesh.ArrayType.Index];

            if (loop != null)
            {
                arrays[(int)Mesh.ArrayType.Bones] = sourceArrays[(int)Mesh.ArrayType.Bones];
                arrays[(int)Mesh.ArrayType.Weights] = sourceArrays[(int)Mesh.ArrayType.Weights];
            }

            // TODO: the original draws the second surface with blend on, also for an opaque sub-effect (shadow.lgo).
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        }

        var isDoubleSided = IsDoubleSided(source);

        return loop != null
            ? new LoadedMesh(mesh, node.CustomAabb, new EffectMeshClip(loop.Frames, loop.Length, MovesUv: false),
                isDoubleSided)
            : new LoadedMesh(mesh, mesh.GetAabb(), BakeUvOffsets(model), isDoubleSided);
    }

    private static bool IsDoubleSided(Mesh mesh)
    {
        return Enumerable.Range(0, mesh.GetSurfaceCount())
            .Any(surface => mesh.SurfaceGetMaterial(surface) is ShaderMaterial { Shader: { } shader }
                            && ModelShaderBuilder.IsDoubleSided(shader));
    }

    private static EffectMeshClip? BakeUvOffsets(Node model)
    {
        foreach (var player in model.GetChildren().OfType<AnimationPlayer>())
        {
            if (!player.Name.ToString().StartsWith(MaterialTracks.PlayerName) || !player.HasAnimation(player.Autoplay))
            {
                continue;
            }

            var animation = player.GetAnimation(player.Autoplay);

            for (var track = 0; track < animation.GetTrackCount(); track++)
            {
                if (animation.TrackGetPath(track).GetConcatenatedSubNames().EndsWith(MaterialTracks.UvOffsetProperty))
                {
                    return BakeUvOffsets(animation, track);
                }
            }
        }

        return null;
    }

    private static EffectMeshClip BakeUvOffsets(Animation animation, int track)
    {
        var frameCount = RigBaker.CountFrames((float)animation.Length);
        var texels = new float[(FirstFrameRow + frameCount) * ChannelsPerUvTexel];

        for (var frame = 0; frame < frameCount; frame++)
        {
            var time = Math.Min(frame / AnimationRate.FramesPerSecond, animation.Length);
            var offset = animation.ValueTrackInterpolate(track, time).AsVector2();

            texels[(FirstFrameRow + frame) * ChannelsPerUvTexel] = offset.X;
            texels[(FirstFrameRow + frame) * ChannelsPerUvTexel + 1] = offset.Y;
        }

        var frames = ImageTexture.CreateFromImage(Image.CreateFromData(1, FirstFrameRow + frameCount, false,
            Image.Format.Rgf, MemoryMarshal.AsBytes(texels.AsSpan())));

        return new EffectMeshClip(frames, (frameCount - 1) / AnimationRate.FramesPerSecond, MovesUv: true);
    }

    public static ArrayMesh Create(string name, int segments)
    {
        using var arrays = new Godot.Collections.Array();
        var primitive = Mesh.PrimitiveType.Triangles;

        arrays.Resize((int)Mesh.ArrayType.Max);

        if (FlatMeshes.TryGetValue(name, out var flat))
        {
            arrays[(int)Mesh.ArrayType.Vertex] = flat.Vertices;
            arrays[(int)Mesh.ArrayType.TexUV] = flat.Uv;
            arrays[(int)Mesh.ArrayType.Index] = flat.Indices;
        }
        else
        {
            var vertices = new Vector3[(segments + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var bottomV = name == BuiltInMesh.Cone ? ConeBottomV : CylinderBottomV;

            for (var i = 0; i <= segments; i++)
            {
                var angle = i * Mathf.Tau / segments;
                var u = 1f - ((float)i / segments);

                vertices[i * 2] = new Vector3(Mathf.Sin(angle), 1, Mathf.Cos(angle));
                vertices[(i * 2) + 1] = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                uv[i * 2] = new Vector2(u, 0);
                uv[(i * 2) + 1] = new Vector2(u, bottomV);
            }

            arrays[(int)Mesh.ArrayType.Vertex] = vertices;
            arrays[(int)Mesh.ArrayType.TexUV] = uv;
            primitive = Mesh.PrimitiveType.TriangleStrip;
        }

        var mesh = new ArrayMesh();

        mesh.AddSurfaceFromArrays(primitive, arrays);

        return mesh;
    }
}
