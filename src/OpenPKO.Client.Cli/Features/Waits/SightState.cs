using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Features.Waits;

public class SightState
{
    private readonly Dictionary<uint, CharacterState> _characters = [];

    private readonly Dictionary<uint, string> _names = [];

    public SightState(ScenarioSession session)
    {
        if (session == null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        session.Subscribe<LoginSucceededEvent>(_ => Clear());
        session.Subscribe<MapEnteredEvent>(_ => Clear());
        session.Subscribe<DisconnectedEvent>(_ => Clear());
        session.Subscribe<CharacterAppearedEvent>(appeared =>
        {
            _characters[appeared.Character.WorldId] = appeared.Character;
            _names[appeared.Character.WorldId] = appeared.Character.Name;
        });
        session.Subscribe<CharacterDisappearedEvent>(disappeared => _characters.Remove(disappeared.WorldId));
        session.Subscribe<CharacterMovedEvent>(moved =>
            Change(moved.WorldId, character => character with { Position = moved.Points[^1] }));
        session.Subscribe<CharacterHitEvent>(hit =>
        {
            if (hit.Target.IsDead)
            {
                Change(hit.WorldId, character => character with { LifeState = CharacterLifeState.Dead });
            }
        });
    }

    public bool IsInSight(string actorName)
    {
        return _characters.Values.Any(character => character.Name == actorName);
    }

    public string? FindName(uint worldId)
    {
        return _names.GetValueOrDefault(worldId);
    }

    public CharacterState? FindNearestLiving(string actorName, Vector2 position)
    {
        return _characters.Values
            .Where(character => character.Name == actorName && !character.IsDead)
            .MinBy(character => Vector2.DistanceSquared(character.Position, position));
    }

    private void Change(uint worldId, Func<CharacterState, CharacterState> change)
    {
        if (_characters.TryGetValue(worldId, out var character))
        {
            _characters[worldId] = change(character);
        }
    }

    private void Clear()
    {
        _characters.Clear();
        _names.Clear();
    }
}
