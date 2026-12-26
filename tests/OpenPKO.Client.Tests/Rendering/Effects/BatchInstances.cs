using Godot;
using OpenPKO.Client.Rendering.Effects;

namespace OpenPKO.Client.Tests.Rendering.Effects;

/// <summary>
/// Reads the instances of a batch from the MultiMesh buffer layout: a 3 x 4 transform by rows, the color, then the
/// custom data.
/// </summary>
internal static class BatchInstances
{
    private const int InstanceFloats = 20;

    public static Transform3D TransformAt(EffectBatch batch, int index)
    {
        var data = batch.Instances;
        var offset = index * InstanceFloats;

        return new Transform3D(
            new Vector3(data[offset], data[offset + 4], data[offset + 8]),
            new Vector3(data[offset + 1], data[offset + 5], data[offset + 9]),
            new Vector3(data[offset + 2], data[offset + 6], data[offset + 10]),
            new Vector3(data[offset + 3], data[offset + 7], data[offset + 11]));
    }

    public static Color ColorAt(EffectBatch batch, int index)
    {
        var data = batch.Instances;
        var offset = (index * InstanceFloats) + 12;

        return new Color(data[offset], data[offset + 1], data[offset + 2], data[offset + 3]);
    }

    public static Vector4 CustomAt(EffectBatch batch, int index)
    {
        var data = batch.Instances;
        var offset = (index * InstanceFloats) + 16;

        return new Vector4(data[offset], data[offset + 1], data[offset + 2], data[offset + 3]);
    }
}
