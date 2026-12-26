using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Combat;

public class HitQueue(TimeProvider timeProvider, TimeSpan waitLimit)
{
    private const int ShortLoopWaitingCount = 2;

    private const double LoopShorteningDivisor = 16;

    private static readonly TimeSpan ShortestLoopTime = TimeSpan.FromMilliseconds(1);

    private readonly List<WaitingHit> _hits = [];

    private readonly Dictionary<uint, OpenAttack> _attacks = [];

    public static bool KillsOnArrival(CharacterHitEvent hit, uint mainCharacterId)
    {
        return (hit.WorldId == mainCharacterId && hit.Target.IsDead)
               || (hit.SourceId == mainCharacterId && hit.Source is { IsDead: true });
    }

    public void Open(uint attackerId, int skillId, HitTrigger trigger, bool isCyclic)
    {
        Close(attackerId);

        _attacks[attackerId] = new OpenAttack(skillId, trigger, isCyclic);
    }

    public void Close(uint attackerId)
    {
        _attacks.Remove(attackerId);

        ReleaseAll(attackerId);
    }

    public void SetFight(uint attackerId, int fightId)
    {
        if (!_attacks.TryGetValue(attackerId, out var attack))
        {
            return;
        }

        if (attack.FightId is { } fight && fight != fightId && !attack.IsCyclic)
        {
            attack.TriggersLeft = null;
        }

        attack.FightId = fightId;
    }

    public void Add(CharacterHitEvent hit)
    {
        var waits = _attacks.TryGetValue(hit.SourceId, out var attack) && attack.SkillId == hit.SkillId
                    && (attack.FightId ?? hit.FightId) == hit.FightId && attack.Trigger != HitTrigger.None
                    && (attack.TriggersLeft != 0 || (attack.IsCyclic && attack.IsPosePlaying));

        _hits.Add(new WaitingHit(hit, timeProvider.GetTimestamp()) { IsReleased = !waits });
    }

    public void Hold(CharacterHitEvent hit)
    {
        _hits.Add(new WaitingHit(hit, timeProvider.GetTimestamp()));
    }

    public void Release(CharacterHitEvent hit)
    {
        foreach (var waiting in _hits)
        {
            if (waiting.Hit == hit)
            {
                waiting.IsReleased = true;
            }
        }
    }

    public void StartPose(uint attackerId, int hitEventCount)
    {
        if (!_attacks.TryGetValue(attackerId, out var attack))
        {
            return;
        }

        attack.IsPosePlaying = true;
        attack.PoseTrigger = attack.Trigger == HitTrigger.Hit && hitEventCount == 0 ? HitTrigger.End : attack.Trigger;
        attack.TriggersLeft = attack.PoseTrigger == HitTrigger.Hit ? hitEventCount : 1;
    }

    public void StopPose(uint attackerId)
    {
        if (!_attacks.TryGetValue(attackerId, out var attack))
        {
            return;
        }

        attack.IsPosePlaying = false;

        if (attack.TriggersLeft == 0)
        {
            ReleaseAll(attackerId);
        }
    }

    public bool ReleaseAtMoment(uint attackerId, HitTrigger moment)
    {
        if (!_attacks.TryGetValue(attackerId, out var attack) || attack.Trigger == HitTrigger.None
            || moment != attack.PoseTrigger)
        {
            return false;
        }

        attack.TriggersLeft = Math.Max((attack.TriggersLeft ?? 1) - 1, 0);

        ReleaseAll(attackerId);

        return true;
    }

    public int CountWaiting(uint attackerId)
    {
        var count = 0;

        foreach (var hit in _hits)
        {
            if (hit.Hit.SourceId == attackerId && IsWaiting(hit))
            {
                count++;
            }
        }

        return count;
    }

    public TimeSpan FindLoopTime(uint attackerId, TimeSpan skillTime)
    {
        var waitingCount = CountWaiting(attackerId);

        return waitingCount >= ShortLoopWaitingCount
            ? TimeSpan.FromTicks(Math.Max((long)(skillTime.Ticks * (1 - (waitingCount / LoopShorteningDivisor))),
                ShortestLoopTime.Ticks))
            : skillTime;
    }

    public IReadOnlyList<CharacterHitEvent> ListQueued(uint targetId)
    {
        return _hits.Where(hit => hit.Hit.WorldId == targetId).Select(hit => hit.Hit).ToArray();
    }

    public bool IsQueued(CharacterHitEvent hit)
    {
        return _hits.Exists(waiting => waiting.Hit == hit);
    }

    public IReadOnlyList<CharacterHitEvent> TakeShownHits()
    {
        if (_hits.Count == 0)
        {
            return [];
        }

        var shown = new List<CharacterHitEvent>();
        var heldTargetIds = new HashSet<uint>();
        var keptCount = 0;

        for (var i = 0; i < _hits.Count; i++)
        {
            var hit = _hits[i];

            if (!IsWaiting(hit) && !heldTargetIds.Contains(hit.Hit.WorldId))
            {
                shown.Add(hit.Hit);

                continue;
            }

            heldTargetIds.Add(hit.Hit.WorldId);
            _hits[keptCount++] = hit;
        }

        _hits.RemoveRange(keptCount, _hits.Count - keptCount);

        return shown;
    }

    private void ReleaseAll(uint attackerId)
    {
        foreach (var hit in _hits)
        {
            if (hit.Hit.SourceId == attackerId)
            {
                hit.IsReleased = true;
            }
        }
    }

    private bool IsWaiting(WaitingHit hit)
    {
        return !hit.IsReleased && timeProvider.GetElapsedTime(hit.Arrival) < waitLimit;
    }

    private class OpenAttack(int skillId, HitTrigger trigger, bool isCyclic)
    {
        public int SkillId { get; } = skillId;

        public HitTrigger Trigger { get; } = trigger;

        public bool IsCyclic { get; } = isCyclic;

        public int? FightId { get; set; }

        public HitTrigger PoseTrigger { get; set; } = trigger;

        public int? TriggersLeft { get; set; }

        public bool IsPosePlaying { get; set; }
    }

    private class WaitingHit(CharacterHitEvent hit, long arrival)
    {
        public CharacterHitEvent Hit { get; } = hit;

        public long Arrival { get; } = arrival;

        public bool IsReleased { get; set; }
    }
}
