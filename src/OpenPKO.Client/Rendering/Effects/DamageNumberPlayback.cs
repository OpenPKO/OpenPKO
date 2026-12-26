using System;
using Godot;

namespace OpenPKO.Client.Rendering.Effects;

// TODO: Read the motion from effect 99 (miss2.par) when the converter writes its Blast2 system.
public class DamageNumberPlayback : EffectPlayback
{
    private const int TextureCellCount = 12;

    private const float GlyphAdvance = 1;

    private const float FrameTime = 0.3f;

    private const float PopTime = FrameTime / 3;

    private const float Speed = 4.5f;

    private const float PopSpeedFactor = 3;

    private const float Gravity = 5;

    private const float ShakeDistance = 0.2f;

    private const float StartHeight = 6;

    private static readonly float[] Sizes = [0.1f, 2.7f, 0.8f, 0.4f, 0.1f];

    private static readonly float[] Alphas = [1, 1, 0.392f, 0, 0];

    private static readonly Vector2 DigitSize = new Vector2(1, 1.4f);

    private static readonly Vector2 MissSize = new Vector2(4, 2);

    private static readonly Vector4 WholeTexture = new Vector4(0, 0, 1, 1);

    private readonly int[] _digits;

    private BatchWriter _writer;

    private float _delay;

    private bool _hasStarted;

    private int _frame;

    private float _timeInFrame;

    private int _shakeStep;

    private Vector3 _position;

    private Vector3 _heldPosition;

    private Vector3 _velocity;

    private float _size;

    private float _alpha;

    public DamageNumberPlayback(EffectBatch batch, int? amount, float delay)
    {
        _digits = amount is { } value ? Array.ConvertAll(value.ToString().ToCharArray(), digit => digit - '0') : [];
        _delay = delay;
        _writer = new BatchWriter(batch);
        _writer.Batch.Reserve(QuadCount);
    }

    private int QuadCount => Math.Max(_digits.Length, 1);

    public override bool Step(float delta, in Transform3D emitter, in Basis board, IRandomSource random,
        ITerrain? terrain)
    {
        if (_delay > 0 && (_delay -= delta) > 0)
        {
            return true;
        }

        if (!_hasStarted)
        {
            Start(emitter.Origin, board.X, random);
        }
        else if (!Advance(delta))
        {
            return false;
        }

        if (_alpha > 0)
        {
            Emit(board.X);
        }

        return true;
    }

    public override void MergeBounds()
    {
        _writer.MergeBounds();
    }

    public override void Release()
    {
        _writer.Batch.Release(QuadCount);
    }

    private void Start(Vector3 origin, Vector3 cameraRight, IRandomSource random)
    {
        var side = new Vector3(cameraRight.X, 0, cameraRight.Z).Normalized();

        _velocity = random.NextSign() ? side : -side;
        _position = origin + (Vector3.Up * StartHeight);
        _size = Sizes[0];
        _alpha = Alphas[0];
        _hasStarted = true;
    }

    private bool Advance(float delta)
    {
        _timeInFrame += delta;

        if (_timeInFrame >= (_frame == 0 ? PopTime : FrameTime))
        {
            _frame++;
            _timeInFrame = 0;
            _heldPosition = _position;
        }

        if (_frame == Sizes.Length)
        {
            return false;
        }

        if (_frame == 1)
        {
            Shake();

            return true;
        }

        var next = Math.Min(_frame + 1, Sizes.Length - 1);
        var weight = _timeInFrame / FrameTime;

        _size = Mathf.Lerp(Sizes[_frame], Sizes[next], weight);
        _alpha = Mathf.Lerp(Alphas[_frame], Alphas[next], weight);
        _position += _velocity * (Speed * (_frame == 0 ? PopSpeedFactor : 1) * delta);
        _velocity.Y -= Gravity * delta;

        return true;
    }

    private void Shake()
    {
        _position = _shakeStep switch
        {
            0 => _heldPosition + (Vector3.Right * ShakeDistance),
            1 => _heldPosition - (Vector3.Right * ShakeDistance),
            _ => _heldPosition,
        };
        _shakeStep++;
    }

    private void Emit(Vector3 cameraRight)
    {
        var index = _writer.Batch.Claim(QuadCount);
        var color = new Color(1, 1, 1, _alpha);
        var quad = _digits.Length > 0 ? DigitSize : MissSize;
        var basis = Basis.FromScale(new Vector3(quad.X * _size, 1, quad.Y * _size));

        for (var i = 0; i < QuadCount; i++)
        {
            var transform = new Transform3D(basis, _position + (cameraRight * (i * GlyphAdvance * _size)));
            var texture = _digits.Length > 0
                ? new Vector4((float)_digits[i] / TextureCellCount, 0, 1f / TextureCellCount, 1)
                : WholeTexture;

            _writer.Write(index + i, in transform, in color, in texture, 0);
        }
    }
}
