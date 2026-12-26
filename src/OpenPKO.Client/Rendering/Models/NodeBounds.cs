using System.Linq;
using Godot;

namespace OpenPKO.Client.Rendering.Models;

public static class NodeBounds
{
    public static Aabb? Measure(Node node, Transform3D toParent)
    {
        Aabb? bounds = null;

        foreach (var child in node.GetChildren().OfType<Node3D>())
        {
            var transform = toParent * child.Transform;

            if (child is VisualInstance3D { Visible: true } visual)
            {
                bounds = Merge(bounds, transform * visual.GetAabb());
            }

            if (Measure(child, transform) is { } childBounds)
            {
                bounds = Merge(bounds, childBounds);
            }
        }

        return bounds;
    }

    private static Aabb Merge(Aabb? bounds, Aabb added)
    {
        return bounds?.Merge(added) ?? added;
    }
}
