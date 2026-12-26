using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Rendering.Models.Animations;

public record RigBake(
    Skin Skin,
    Texture2D Texture,
    IReadOnlyDictionary<string, BakedClip> Clips,
    IReadOnlyDictionary<uint, BakedDummy> Dummies,
    Transform3D SkeletonTransform,
    Aabb RestBounds,
    Aabb Bounds)
{
    private const int CornerCount = 8;

    // TODO: measure the bounds of each bind if a part shows cut off at the edge of the screen; a vertex is taken to
    // stay as far outside the joints as in the rest pose.
    public Aabb MeasureSkinnedBounds(Aabb rest)
    {
        var overhang = Mathf.Max(0f, Mathf.Max(MaxAxis(RestBounds.Position - rest.Position),
            MaxAxis(rest.End - RestBounds.End)));

        return Bounds.Grow(overhang).Merge(rest);
    }

    public Aabb MeasureRigidBounds(Transform3D fromBone, Aabb mesh)
    {
        var radius = 0f;

        for (var corner = 0; corner < CornerCount; corner++)
        {
            radius = Mathf.Max(radius, (fromBone * mesh.GetEndpoint(corner)).Length());
        }

        return Bounds.Grow(radius);
    }

    private static float MaxAxis(Vector3 vector)
    {
        return Mathf.Max(vector.X, Mathf.Max(vector.Y, vector.Z));
    }
}
