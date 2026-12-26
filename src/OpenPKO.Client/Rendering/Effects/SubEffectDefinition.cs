using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Contracts.Assets.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public class SubEffectDefinition
{
    private static readonly Vector4 WholeTexture = new Vector4(0, 0, 1, 1);

    private readonly SubEffectKey[] _keys;

    public SubEffectDefinition(IReadOnlyList<DrawKey> drawKeys, IReadOnlyList<SubEffectKey> keys)
    {
        DrawKeys = drawKeys;
        _keys = keys.ToArray();
        Length = _keys.Sum(key => key.Time);
    }

    public IReadOnlyList<DrawKey> DrawKeys { get; }

    public float Length { get; }

    public float TextureFrameTime { get; init; }

    public UvSource UvSource { get; init; }

    public IReadOnlyList<Rect2> UvRects { get; init; } = [];

    public float UvFrameTime { get; init; }

    public AxisRotation? RotationLoop { get; init; }

    public bool RotatesToBoard { get; init; } = true;

    public SubEffectSample Sample(float time)
    {
        var last = _keys.Length - 1;
        var index = 0;
        var keyTime = time;

        while (index < last && keyTime >= _keys[index].Time)
        {
            keyTime -= _keys[index].Time;
            index++;
        }

        var from = _keys[index];
        var to = _keys[index == last ? 0 : index + 1];
        var weight = from.Time > 0 ? Mathf.Min(keyTime / from.Time, 1f) : 0f;
        var shape = from.Shape.Lerp(to.Shape, weight);
        var custom = DrawKeys[0].IsShape ? new Vector4(shape.X, shape.Y, shape.Z, 0) : SampleUv(time);

        return new SubEffectSample(from.Scale.Lerp(to.Scale, weight), from.Angle.Lerp(to.Angle, weight),
            from.Position.Lerp(to.Position, weight), from.Color.Lerp(to.Color, weight), custom,
            FrameAt(time, TextureFrameTime, DrawKeys.Count));
    }

    private Vector4 SampleUv(float time)
    {
        if (UvSource == UvSource.Mesh || UvRects.Count == 0)
        {
            return WholeTexture;
        }

        var index = FrameAt(time, UvFrameTime, UvRects.Count);
        var rect = UvRects[index];

        if (UvSource == UvSource.UvScroll && UvFrameTime > 0)
        {
            var next = UvRects[Math.Min(index + 1, UvRects.Count - 1)];
            var weight = (time / UvFrameTime) - Mathf.Floor(time / UvFrameTime);

            rect = new Rect2(rect.Position.Lerp(next.Position, weight), rect.Size.Lerp(next.Size, weight));
        }

        return new Vector4(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);
    }

    private static int FrameAt(float time, float frameTime, int frameCount)
    {
        return frameCount <= 1 || frameTime <= 0 ? 0 : (int)(time / frameTime) % frameCount;
    }
}
