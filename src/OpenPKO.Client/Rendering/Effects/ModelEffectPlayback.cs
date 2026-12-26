using System;
using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public class ModelEffectPlayback : EffectPlayback
{
    private static readonly float[] FullAlpha = [1f];

    private readonly ModelEffectDefinition _effect;

    private readonly bool _loops;

    private int _instanceCount;

    private readonly BatchWriter[][] _writers;

    private float _time;

    private double _age;

    public ModelEffectPlayback(ModelEffectDefinition effect, bool loops, int instanceCount,
        Func<DrawKey, EffectBatch> findBatch)
    {
        _effect = effect;
        _loops = loops;
        _instanceCount = instanceCount;
        _writers = new BatchWriter[effect.SubEffects.Count][];

        for (var i = 0; i < _writers.Length; i++)
        {
            var drawKeys = effect.SubEffects[i].DrawKeys;

            _writers[i] = new BatchWriter[drawKeys.Count];

            for (var frame = 0; frame < drawKeys.Count; frame++)
            {
                _writers[i][frame] = new BatchWriter(findBatch(drawKeys[frame]));
                _writers[i][frame].Batch.Reserve(instanceCount);
            }
        }
    }

    public override bool Step(float delta, in Transform3D emitter, in Basis board, IRandomSource random,
        ITerrain? terrain)
    {
        if (!Advance(delta))
        {
            return false;
        }

        Emit(new ReadOnlySpan<Transform3D>(in emitter), FullAlpha);

        return true;
    }

    public bool Advance(float delta)
    {
        var length = _effect.Length;

        _time += delta;
        _age += delta;

        if (_time < length)
        {
            return true;
        }

        if (!_loops)
        {
            return false;
        }

        _time = length > 0 ? _time % length : 0f;

        return true;
    }

    public void Emit(ReadOnlySpan<Transform3D> emitters, ReadOnlySpan<float> alphas, bool isBoundToBones = false)
    {
        var subEffects = _effect.SubEffects;
        var whole = _effect.Rotation?.At(_age) ?? Basis.Identity;

        for (var i = 0; i < subEffects.Count; i++)
        {
            var subEffect = subEffects[i];

            if (_time >= subEffect.Length)
            {
                continue;
            }

            var sample = subEffect.Sample(_time);
            var isBillboard = subEffect.DrawKeys[0].Billboard;
            var keepsBasis = !isBillboard || subEffect.RotatesToBoard;
            var local = Basis.FromScale(sample.Scale);

            if (!isBillboard)
            {
                local = Basis.FromEuler(sample.Angle, EulerOrder.Zxy) * local;
            }

            if (subEffect.RotationLoop is { } rotationLoop)
            {
                local = rotationLoop.At(_age) * local;
            }

            local = whole * local;

            var position = whole * sample.Position;
            ref var writer = ref _writers[i][sample.TextureFrame];
            var first = writer.Batch.Claim(emitters.Length);

            for (var j = 0; j < emitters.Length; j++)
            {
                var emitter = emitters[j];
                var basis = !keepsBasis ? Basis.Identity
                    : isBillboard && isBoundToBones ? ScaleOf(emitter.Basis) * local
                    : emitter.Basis * local;
                var transform = new Transform3D(basis,
                    isBillboard && isBoundToBones ? emitter.Origin : emitter * position);
                var color = sample.Color;

                if (alphas[j] < 1)
                {
                    color.A = alphas[j];
                }

                writer.Write(first + j, in transform, in color, sample.Custom, (float)_age);
            }
        }
    }

    private static Basis ScaleOf(in Basis basis)
    {
        return Basis.FromScale(new Vector3(basis.X.Length(), basis.Y.Length(), basis.Z.Length()));
    }

    public void Reserve(int instanceCount)
    {
        _instanceCount += instanceCount;

        foreach (var frames in _writers)
        {
            foreach (var writer in frames)
            {
                writer.Batch.Reserve(instanceCount);
            }
        }
    }

    public override void MergeBounds()
    {
        foreach (var frames in _writers)
        {
            for (var frame = 0; frame < frames.Length; frame++)
            {
                frames[frame].MergeBounds();
            }
        }
    }

    public override void Release()
    {
        foreach (var frames in _writers)
        {
            foreach (var writer in frames)
            {
                writer.Batch.Release(_instanceCount);
            }
        }
    }
}
