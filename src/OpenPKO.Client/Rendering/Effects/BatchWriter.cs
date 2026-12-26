using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public struct BatchWriter(EffectBatch batch)
{
    public readonly EffectBatch Batch = batch;

    private Aabb _bounds;

    private bool _hasBounds;

    public void Write(int index, in Transform3D transform, in Color color, in Vector4 custom, float age)
    {
        var bounds = Batch.Write(index, transform, color,
            Batch.IsAnimated ? new Vector4(age, custom.Y, custom.Z, custom.W) : custom);

        _bounds = _hasBounds ? _bounds.Merge(bounds) : bounds;
        _hasBounds = true;
    }

    public void MergeBounds()
    {
        if (!_hasBounds)
        {
            return;
        }

        Batch.Merge(_bounds);
        _hasBounds = false;
    }
}
