using System;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public class SkillRepeat
{
    private double _interval;

    private double _nextTurn;

    private double _readyTime;

    public SkillEntry? Skill { get; private set; }

    public static bool CanRepeat(SkillEntry skill)
    {
        return !skill.Cast.Repeats && skill.Target.Distance > 0f;
    }

    public void Start(SkillEntry skill, double interval, double now)
    {
        Skill = CanRepeat(skill) ? skill : null;
        _interval = interval;
        _nextTurn = now + interval;
    }

    public void Stop()
    {
        Skill = null;
    }

    public void Delay(double readyTime)
    {
        _readyTime = readyTime;
    }

    public bool TakeTurn(double now, Func<bool> canCast)
    {
        if (Skill == null || now < _readyTime || now < _nextTurn)
        {
            return false;
        }

        _nextTurn = now + _interval;

        if (canCast())
        {
            return true;
        }

        Stop();

        return false;
    }
}
