using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Godot;
using Top.Logging;

namespace Top.Client.Rendering.Models;

internal class ImportQueue(int workerCount, double mainThreadMilliseconds)
{
    private const int LoadChecksPerFrame = 64;

    private readonly object _lock = new object();

    private readonly List<ImportUnit>[] _queued = [[], []];

    private readonly List<ImportUnit> _ready = [];

    private readonly List<ImportUnit> _loading = [];

    private readonly long _mainThreadTicks = (long)(mainThreadMilliseconds * Stopwatch.Frequency / 1000);

    private bool _isStarted;

    public long MainThreadTicks { get; private set; }

    public void Add(ImportUnit unit, ImportLevel level, CancellationToken cancellationToken)
    {
        Start();

        lock (_lock)
        {
            unit.Tokens.Add(cancellationToken);

            if (unit.Level == null)
            {
                unit.Level = level;
                _queued[(int)level].Add(unit);
                Monitor.PulseAll(_lock);
            }
            else if (level < unit.Level && _queued[(int)unit.Level].Remove(unit))
            {
                unit.Level = level;
                _queued[(int)level].Add(unit);
            }
        }
    }

    public void AddMainThreadWork(ImportUnit unit, CancellationToken cancellationToken)
    {
        Start();

        lock (_lock)
        {
            unit.Tokens.Add(cancellationToken);
            unit.IsGenerated = true;
            _ready.Add(unit);
        }
    }

    private void Start()
    {
        if (_isStarted)
        {
            return;
        }

        _isStarted = true;

        for (var worker = 0; worker < Math.Max(1, workerCount); worker++)
        {
            new Thread(Work) { IsBackground = true, Name = $"Import worker {worker}" }.Start();
        }

        ((SceneTree)Engine.GetMainLoop()).ProcessFrame += RunMainThreadWork;
    }

    private void Work()
    {
        while (true)
        {
            if (TakeNext() is not { } unit)
            {
                WaitForWork();

                continue;
            }

            try
            {
                unit.Generate();
            }
            catch (Exception exception)
            {
                Log.Error($"{unit} broke while loading", exception);
            }
            finally
            {
                unit.IsGenerated = true;

                lock (_lock)
                {
                    _ready.Add(unit);
                }
            }
        }
    }

    private ImportUnit? TakeNext()
    {
        lock (_lock)
        {
            foreach (var level in _queued)
            {
                while (level.Count > 0)
                {
                    var unit = level[0];

                    level.RemoveAt(0);

                    if (unit.IsWanted)
                    {
                        return unit;
                    }

                    _ready.Add(unit);
                }
            }

            return null;
        }
    }

    private void WaitForWork()
    {
        lock (_lock)
        {
            while (Array.TrueForAll(_queued, level => level.Count == 0))
            {
                Monitor.Wait(_lock);
            }
        }
    }

    // Pack stays on the main thread. On a worker, pack waits for the rendering server flush, about two frames for
    // each mesh. Two threads that packed at the same time caused a crash in the engine's cache of class default
    // values, which has no lock.
    private void RunMainThreadWork()
    {
        var started = Stopwatch.GetTimestamp();
        var deadline = started + _mainThreadTicks;
        var packed = 0;

        TakeLoaded();

        while ((packed == 0 || Stopwatch.GetTimestamp() < deadline) && TakeReady() is { } unit)
        {
            Complete(unit);
            packed++;
        }

        MainThreadTicks += Stopwatch.GetTimestamp() - started;
    }

    private void TakeLoaded()
    {
        var waiting = 0;

        for (var i = 0; i < _loading.Count && waiting < LoadChecksPerFrame;)
        {
            if (!_loading[i].IsLoaded)
            {
                waiting++;
                i++;

                continue;
            }

            lock (_lock)
            {
                _ready.Add(_loading[i]);
            }

            _loading.RemoveAt(i);
        }
    }

    private bool Requeue(ImportUnit unit)
    {
        lock (_lock)
        {
            if (!unit.IsWanted)
            {
                return false;
            }

            _queued[(int)unit.Level!].Add(unit);
            Monitor.PulseAll(_lock);

            return true;
        }
    }

    private ImportUnit? TakeReady()
    {
        lock (_lock)
        {
            if (_ready.Count == 0)
            {
                return null;
            }

            var unit = _ready[0];

            _ready.RemoveAt(0);

            return unit;
        }
    }

    private void Complete(ImportUnit unit)
    {
        if (!unit.IsGenerated)
        {
            if (Requeue(unit))
            {
                return;
            }

            unit.Drop();
            unit.Cancel();

            return;
        }

        if (!unit.IsLoaded)
        {
            _loading.Add(unit);

            return;
        }

        try
        {
            unit.Pack();
        }
        catch (Exception exception)
        {
            Log.Error($"{unit} broke while loading", exception);
        }

        if (!unit.IsGenerated)
        {
            if (!Requeue(unit))
            {
                unit.Drop();
                unit.Cancel();
            }

            return;
        }

        unit.Finish();
    }
}
