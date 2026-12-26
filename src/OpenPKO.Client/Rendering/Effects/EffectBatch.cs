using System;
using System.Threading;
using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public class EffectBatch
{
    private const int InstanceStride = 20;

    private const int FirstCapacity = 8;

    private Aabb _meshBounds;

    private Vector3 _billboardExtent;

    private int _reserved;

    private int _count;

    private bool _hasBounds;

    public EffectBatch(DrawKey key, Aabb meshBounds)
    {
        Key = key;
        MeshBounds = meshBounds;
    }

    public DrawKey Key { get; }

    public Aabb MeshBounds
    {
        get => _meshBounds;
        set
        {
            _meshBounds = value;
            _billboardExtent = value.Position.Abs().Max(value.End.Abs());
        }
    }

    public float[] Instances { get; private set; } = new float[FirstCapacity * InstanceStride];

    public int Capacity => Instances.Length / InstanceStride;

    public int Count => _count;

    public ReadOnlySpan<float> SliceInstances(int count) => Instances.AsSpan(0, count * InstanceStride);

    public Aabb Bounds { get; private set; }

    public bool IsAnimated { get; set; }

    public void Reserve(int count)
    {
        _reserved += count;

        if (_reserved > Capacity)
        {
            var instances = Instances;

            Array.Resize(ref instances, Math.Max(_reserved, Capacity * 2) * InstanceStride);
            Instances = instances;
        }
    }

    public void Release(int count)
    {
        _reserved -= count;
    }

    public void Clear()
    {
        _count = 0;
        _hasBounds = false;
        Bounds = default;
    }

    public int Claim(int count)
    {
        return Interlocked.Add(ref _count, count) - count;
    }

    public Aabb Write(int index, in Transform3D transform, in Color color, in Vector4 custom)
    {
        var data = Instances;
        var offset = index * InstanceStride;
        var basis = transform.Basis;
        var origin = transform.Origin;

        data[offset] = basis.X.X;
        data[offset + 1] = basis.Y.X;
        data[offset + 2] = basis.Z.X;
        data[offset + 3] = origin.X;
        data[offset + 4] = basis.X.Y;
        data[offset + 5] = basis.Y.Y;
        data[offset + 6] = basis.Z.Y;
        data[offset + 7] = origin.Y;
        data[offset + 8] = basis.X.Z;
        data[offset + 9] = basis.Y.Z;
        data[offset + 10] = basis.Z.Z;
        data[offset + 11] = origin.Z;
        data[offset + 12] = color.R;
        data[offset + 13] = color.G;
        data[offset + 14] = color.B;
        data[offset + 15] = color.A;
        data[offset + 16] = custom.X;
        data[offset + 17] = custom.Y;
        data[offset + 18] = custom.Z;
        data[offset + 19] = custom.W;

        return Key.Billboard ? BillboardBounds(transform)
            : Key.IsShape ? transform * ShapeBounds(custom)
            : transform * _meshBounds;
    }

    public void Merge(in Aabb bounds)
    {
        Bounds = _hasBounds ? Bounds.Merge(bounds) : bounds;
        _hasBounds = true;
    }

    private static Aabb ShapeBounds(in Vector4 shape)
    {
        var radius = Mathf.Max(Mathf.Abs(shape.X), Mathf.Abs(shape.Y));

        return new Aabb(new Vector3(-radius, Mathf.Min(0, shape.Z), -radius),
            new Vector3(radius * 2, Mathf.Abs(shape.Z), radius * 2));
    }

    private Aabb BillboardBounds(in Transform3D transform)
    {
        var basis = transform.Basis;
        var halfSize = (basis.X.Length() * _billboardExtent.X) + (basis.Y.Length() * _billboardExtent.Y)
                                                           + (basis.Z.Length() * _billboardExtent.Z);
        var extent = new Vector3(halfSize, halfSize, halfSize);

        return new Aabb(transform.Origin - extent, extent * 2);
    }
}
