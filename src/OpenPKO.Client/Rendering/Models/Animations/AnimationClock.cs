using System;
using System.Collections.Generic;
using System.Threading;
using Godot;

namespace OpenPKO.Client.Rendering.Models.Animations;

public static class AnimationClock
{
    private const double MicrosecondsPerSecond = 1_000_000.0;

    private static readonly StringName TimeParameter = "animation_time";

    private static readonly List<Action<double>> Steps = [];

    private static Action<double>[] _running = [];

    private static bool _isStarted;

    private static bool _hasChanged;

    private static ulong _origin;

    private static double _now;

    // TODO: move the time origin if sessions run longer than about a day; the shader reads the time as a 32-bit
    // float, so the animation steps get coarse after that.
    public static double Now => Volatile.Read(ref _now);

    public static void Add(Action<double> step)
    {
        Start();

        Steps.Add(step);
        _hasChanged = true;
    }

    public static void Remove(Action<double> step)
    {
        Steps.Remove(step);
        _hasChanged = true;
    }

    public static void Start()
    {
        if (_isStarted)
        {
            return;
        }

        _isStarted = true;
        _origin = Time.GetTicksUsec();

        ((SceneTree)Engine.GetMainLoop()).ProcessFrame += Advance;
    }

    private static void Advance()
    {
        var now = (Time.GetTicksUsec() - _origin) / MicrosecondsPerSecond;

        Volatile.Write(ref _now, now);
        RenderingServer.GlobalShaderParameterSet(TimeParameter, (float)now);

        if (_hasChanged)
        {
            _running = Steps.ToArray();
            _hasChanged = false;
        }

        foreach (var step in _running)
        {
            step(now);
        }
    }
}
