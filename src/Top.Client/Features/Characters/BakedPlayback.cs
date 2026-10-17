using System;
using System.Collections.Generic;
using Godot;
using Top.Client.Rendering.Models.Animations;
using Top.Contracts.Tables.Rigs;

namespace Top.Client.Features.Characters;

public class BakedPlayback
{
    private const int RestRow = 0;

    private const float MinimumSpeed = 0.001f;

    private static readonly StringName ClipA = "clip_a";

    private static readonly StringName ClipB = "clip_b";

    private static readonly StringName Fade = "fade";

    private readonly RigBake? _bake;

    private readonly Action<RigAction, string> _fire;

    private readonly Action<double> _step;

    private readonly List<MeshInstance3D> _meshes = [];

    private readonly object _globalTransformLock = new object();

    private Transform3D _globalTransform = Transform3D.Identity;

    private volatile ClipMix _mix = new ClipMix(new ClipPlay(new BakedClip(RestRow, 1, 0f), 0.0, 1f, false), null,
        0.0, 0f);

    private RigAction? _action;

    private bool _isFinished;

    private long _eventCycle;

    private double _eventTime;

    private double _stepTime;

    private bool _isRunning;

    public BakedPlayback(RigBake? bake, Action<RigAction, string> fire)
    {
        _bake = bake;
        _fire = fire;
        _step = Advance;
    }

    public AnimationPlayer? AnimationPlayer { get; set; }

    public void Start(Transform3D globalTransform)
    {
        Move(globalTransform);

        if (_isRunning)
        {
            return;
        }

        _isRunning = true;
        AnimationClock.Add(_step);
    }

    public void Stop()
    {
        _isRunning = false;
        AnimationClock.Remove(_step);
    }

    public void Move(Transform3D globalTransform)
    {
        lock (_globalTransformLock)
        {
            _globalTransform = globalTransform;
        }
    }

    public void Add(MeshInstance3D mesh)
    {
        _meshes.Add(mesh);
        Apply(mesh, _mix);
    }

    public void Remove(MeshInstance3D mesh)
    {
        _meshes.Remove(mesh);
    }

    public void Play(RigAction action, BakedClip clip, bool loops, float blend, float speed)
    {
        var now = AnimationClock.Now;
        var mix = _mix;
        var current = mix.Current;

        speed = Math.Max(speed, MinimumSpeed);

        if (_action?.Id == action.Id && current.Clip == clip && !_isFinished)
        {
            _action = action;
            _eventCycle = 0;

            Replace(mix, (current with { Speed = speed, Loops = loops }).Rebase(now, current.Position(now)));

            return;
        }

        var next = new ClipPlay(clip, now, speed, loops);

        _mix = blend > 0f
            ? new ClipMix(mix.B != null && mix.Weight(now) > 0.5f ? mix.B : mix.A, next, now, blend)
            : new ClipMix(next, null, 0.0, 0f);
        _action = action;
        _isFinished = false;
        _eventCycle = 0;
        _eventTime = 0.0;

        ApplyAll();
        _fire(action, AnimationEvent.Begin);
    }

    public void Continue(RigAction action, BakedClip clip)
    {
        var now = AnimationClock.Now;
        var mix = _mix;
        var changed = mix.Current with { Clip = clip };
        var position = _isFinished ? clip.Length : changed.Place(mix.Current.Position(now));

        _action = action;
        _eventCycle = 0;
        _eventTime = position;

        Replace(mix, changed.Rebase(now, position));
    }

    public Transform3D? GetDummyTransform(uint dummyId)
    {
        if (_bake == null || !_bake.Dummies.TryGetValue(dummyId, out var dummy))
        {
            return null;
        }

        Transform3D globalTransform;

        lock (_globalTransformLock)
        {
            globalTransform = _globalTransform;
        }

        return globalTransform * _bake.SkeletonTransform * _mix.Sample(dummy.Rows, AnimationClock.Now) * dummy.BindOffset;
    }

    private void Advance(double now)
    {
        if (!_isRunning)
        {
            return;
        }

        var step = now - _stepTime;
        var mix = _mix;

        _stepTime = now;

        if (mix.B != null && now >= mix.FadeStart + mix.FadeLength)
        {
            _mix = mix = new ClipMix(mix.B, null, 0.0, 0f);

            ApplyAll();
        }

        if (_action is not { } action)
        {
            return;
        }

        var play = mix.Current;
        var length = play.Clip.Length;
        var time = play.ClipTime(now);

        if (AnimationPlayer is { } player)
        {
            player.Advance(step);
            player.Seek(play.Place(time), update: true);
        }

        if (_isFinished)
        {
            return;
        }

        if (play.Loops && length > 0f)
        {
            var cycle = (long)Math.Floor(time / length);

            while (_eventCycle < cycle)
            {
                if (!FireEventsBetween(action, _eventTime, double.PositiveInfinity)
                    || !Fire(action, AnimationEvent.End)
                    || !Fire(action, AnimationEvent.Begin))
                {
                    return;
                }

                _eventCycle++;
                _eventTime = 0.0;
            }

            var position = time - cycle * length;

            if (FireEventsBetween(action, _eventTime, position))
            {
                _eventTime = position;
            }

            return;
        }

        if (time < length)
        {
            if (FireEventsBetween(action, _eventTime, time))
            {
                _eventTime = time;
            }

            return;
        }

        if (FireEventsBetween(action, _eventTime, double.PositiveInfinity))
        {
            _isFinished = true;
            Fire(action, AnimationEvent.End);
        }
    }

    private bool FireEventsBetween(RigAction action, double from, double to)
    {
        foreach (var animationEvent in action.Events ?? [])
        {
            if (animationEvent.Time >= from && animationEvent.Time < to && !Fire(action, animationEvent.Name))
            {
                return false;
            }
        }

        return true;
    }

    private bool Fire(RigAction action, string name)
    {
        _fire(action, name);

        return _action == action;
    }

    private void Replace(ClipMix mix, ClipPlay play)
    {
        _mix = mix.B == null ? mix with { A = play } : mix with { B = play };

        ApplyAll();
    }

    private void ApplyAll()
    {
        var mix = _mix;

        foreach (var mesh in _meshes)
        {
            Apply(mesh, mix);
        }
    }

    private static void Apply(MeshInstance3D mesh, ClipMix mix)
    {
        mesh.SetInstanceShaderParameter(ClipA, mix.A.ToVector());
        mesh.SetInstanceShaderParameter(ClipB, (mix.B ?? mix.A).ToVector());
        mesh.SetInstanceShaderParameter(Fade, mix.ToFadeVector());
    }

    private record ClipPlay(BakedClip Clip, double Start, float Speed, bool Loops)
    {
        private float FrameRate => Clip.Length > 0f ? (Clip.FrameCount - 1) / Clip.Length * Speed : 0f;

        public double ClipTime(double now)
        {
            return Math.Max(now - Start, 0.0) * Speed;
        }

        public double Position(double now)
        {
            return Place(ClipTime(now));
        }

        public double Place(double time)
        {
            return Loops && Clip.Length > 0f
                ? time - Math.Floor(time / Clip.Length) * Clip.Length
                : Math.Min(time, Clip.Length);
        }

        public ClipPlay Rebase(double now, double position)
        {
            return this with { Start = now - position / Speed };
        }

        public Vector4 ToVector()
        {
            return new Vector4(Clip.FirstRow, Clip.FrameCount, (float)Start, FrameRate);
        }

        public Transform3D Sample(Transform3D[] rows, double now)
        {
            var last = Clip.FrameCount - 1;
            var frame = Math.Max(now - Start, 0.0) * FrameRate;

            frame = Loops && last > 0 ? frame - Math.Floor(frame / last) * last : Math.Min(frame, last);

            var first = (int)Math.Floor(frame);

            return Mix(rows[Clip.FirstRow + first], rows[Clip.FirstRow + Math.Min(first + 1, last)],
                (float)(frame - first));
        }
    }

    private record ClipMix(ClipPlay A, ClipPlay? B, double FadeStart, float FadeLength)
    {
        public ClipPlay Current => B ?? A;

        public float Weight(double now)
        {
            return B == null ? 0f : (float)Math.Clamp((now - FadeStart) / FadeLength, 0.0, 1.0);
        }

        public Vector4 ToFadeVector()
        {
            return new Vector4((float)FadeStart, B == null ? 0f : FadeLength, A.Loops ? 1f : 0f,
                B is { Loops: true } ? 1f : 0f);
        }

        public Transform3D Sample(Transform3D[] rows, double now)
        {
            var pose = A.Sample(rows, now);

            return B == null ? pose : Mix(pose, B.Sample(rows, now), Weight(now));
        }
    }

    private static Transform3D Mix(Transform3D from, Transform3D to, float weight)
    {
        return new Transform3D(
            from.Basis.Column0.Lerp(to.Basis.Column0, weight),
            from.Basis.Column1.Lerp(to.Basis.Column1, weight),
            from.Basis.Column2.Lerp(to.Basis.Column2, weight),
            from.Origin.Lerp(to.Origin, weight));
    }
}
