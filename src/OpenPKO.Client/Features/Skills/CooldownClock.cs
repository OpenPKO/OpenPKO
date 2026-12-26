using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public class CooldownClock
{
    private const string NotReadyKey = "skill-check.not-ready";

    private readonly Dictionary<int, Run> _runs = [];

    public void Start(int skillId, float length, DateTime now)
    {
        if (length > 0f)
        {
            _runs[skillId] = new Run(now + TimeSpan.FromSeconds(length), TimeSpan.FromSeconds(length));
        }
    }

    public void Stop(int skillId)
    {
        _runs.Remove(skillId);
    }

    public void FollowFight(int skillId, FightStates fightState)
    {
        if ((fightState & FightStates.Off) != 0)
        {
            Stop(skillId);
        }
    }

    public void Clear()
    {
        _runs.Clear();
    }

    public bool IsRunning(int skillId, DateTime now)
    {
        return _runs.TryGetValue(skillId, out var run) && run.EndsAt > now;
    }

    public float MeasureLeft(int skillId, DateTime now)
    {
        return _runs.TryGetValue(skillId, out var run)
            ? Math.Clamp((float)((run.EndsAt - now) / run.Length), 0f, 1f)
            : 0f;
    }

    public CastFailure? Check(SkillEntry skill, DateTime now)
    {
        if (skill == null)
        {
            throw new ArgumentNullException(nameof(skill));
        }

        if (!IsRunning(skill.Id, now))
        {
            return null;
        }

        var seconds = TakeNoticeSeconds(skill.Id, now);

        return new CastFailure(seconds == null
            ? null
            : new LocalizedText(NotReadyKey, new Dictionary<string, object> { ["name"] = skill.Name, ["seconds"] = seconds }));
    }

    public int? TakeNoticeSeconds(int skillId, DateTime now)
    {
        if (!_runs.TryGetValue(skillId, out var run))
        {
            return null;
        }

        var seconds = (int)Math.Floor((run.EndsAt - now).TotalSeconds);

        if (seconds <= 0 || seconds == run.NoticeSeconds)
        {
            return null;
        }

        run.NoticeSeconds = seconds;

        return seconds;
    }

    private record Run(DateTime EndsAt, TimeSpan Length)
    {
        public int? NoticeSeconds { get; set; }
    }
}
