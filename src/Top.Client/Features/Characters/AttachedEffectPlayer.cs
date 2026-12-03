using System;
using System.Collections.Generic;
using Top.Client.Rendering.Effects;
using Top.Contracts.Tables.Effects;

namespace Top.Client.Features.Characters;

public class AttachedEffectPlayer(EffectRenderer effectRenderer, IFollowedObject body, IReadOnlyList<int> effectIds)
{
    private readonly List<EffectEntry> _runningEntries = [];

    private PlayGroup? _staying;

    private PlayGroup? _running;

    private bool _isRunning;

    public void Start()
    {
        if (_staying != null)
        {
            return;
        }

        _staying = new PlayGroup(effectRenderer.Manager);
        _running = _isRunning ? new PlayGroup(effectRenderer.Manager) : null;

        LoadEffects(_staying);
    }

    public void Stop()
    {
        _staying?.Close();
        _running?.Close();
        _staying = null;
        _running = null;
        _runningEntries.Clear();
    }

    public void ChangeRunning(bool isRunning)
    {
        if (isRunning == _isRunning)
        {
            return;
        }

        _isRunning = isRunning;
        _running?.Close();
        _running = isRunning && _staying != null ? new PlayGroup(effectRenderer.Manager) : null;

        if (_running is not { } running)
        {
            return;
        }

        foreach (var entry in _runningEntries)
        {
            Play(entry, running);
        }
    }

    private async void LoadEffects(PlayGroup staying)
    {
        foreach (var effectId in effectIds)
        {
            var entry = await effectRenderer.FindEntry(effectId);

            if (staying.IsClosed)
            {
                return;
            }

            if (entry == null)
            {
                continue;
            }

            if (!entry.ShowsWhileRunning)
            {
                Play(entry, staying);

                continue;
            }

            _runningEntries.Add(entry);

            if (_running is { } running)
            {
                Play(entry, running);
            }
        }
    }

    private async void Play(EffectEntry entry, PlayGroup group)
    {
        foreach (var dummy in entry.Dummies)
        {
            var id = await effectRenderer.Start(entry, body, dummy >= 0 ? FollowMode.Bind : FollowMode.Follow,
                (uint)Math.Max(dummy, 0), entry.Loops);

            if (id is { } started)
            {
                group.Add(started);
            }
        }
    }

    private sealed class PlayGroup(EffectManager manager)
    {
        private readonly List<int> _ids = [];

        public bool IsClosed { get; private set; }

        public void Add(int id)
        {
            if (IsClosed)
            {
                manager.Stop(id);

                return;
            }

            _ids.Add(id);
        }

        public void Close()
        {
            IsClosed = true;

            foreach (var id in _ids)
            {
                manager.Stop(id);
            }

            _ids.Clear();
        }
    }
}
