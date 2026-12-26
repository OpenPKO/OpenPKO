using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.Characters;

namespace OpenPKO.Client.Features.Combat;

public class BossWatch : IDisposable
{
    private readonly CharacterRegistry _registry;

    private readonly PlayerAttack _playerAttack;

    private readonly Character _mainCharacter;

    private readonly Action<Character?> _setBoss;

    private readonly List<Character> _bosses;

    private Character? _selectedBoss;

    public BossWatch(CharacterRegistry registry, PlayerAttack playerAttack, Character mainCharacter,
        Action<Character?> setBoss)
    {
        _registry = registry;
        _playerAttack = playerAttack;
        _mainCharacter = mainCharacter;
        _setBoss = setBoss;
        _bosses = registry.Characters.Where(character => character.IsBoss).ToList();

        _registry.CharacterAdded += AddBoss;
        _registry.CharacterRemoved += RemoveBoss;
        _playerAttack.TargetChanged += SelectBoss;

        SelectBoss();
    }

    public void Dispose()
    {
        _registry.CharacterAdded -= AddBoss;
        _registry.CharacterRemoved -= RemoveBoss;
        _playerAttack.TargetChanged -= SelectBoss;

        ChangeSelectedBoss(null);
    }

    private void AddBoss(Character character)
    {
        if (!character.IsBoss)
        {
            return;
        }

        _bosses.Add(character);

        SelectBoss();
    }

    private void RemoveBoss(Character character)
    {
        if (_bosses.Remove(character))
        {
            SelectBoss();
        }
    }

    private void FollowBossState(Character boss)
    {
        if (boss.IsDead)
        {
            SelectBoss();
        }
    }

    private void SelectBoss()
    {
        var target = _playerAttack.Target;

        ChangeSelectedBoss(target is { IsDead: false } && _bosses.Contains(target) ? target : FindNearestBoss());
    }

    private Character? FindNearestBoss()
    {
        var point = _mainCharacter.Motion.MapPosition;

        return _bosses.Where(boss => !boss.IsDead).MinBy(boss => boss.Motion.MapPosition.DistanceSquaredTo(point));
    }

    private void ChangeSelectedBoss(Character? boss)
    {
        if (boss == _selectedBoss)
        {
            return;
        }

        if (_selectedBoss != null)
        {
            _selectedBoss.StateChanged -= FollowBossState;
        }

        _selectedBoss = boss;

        if (boss != null)
        {
            boss.StateChanged += FollowBossState;
        }

        _setBoss(boss);
    }
}
