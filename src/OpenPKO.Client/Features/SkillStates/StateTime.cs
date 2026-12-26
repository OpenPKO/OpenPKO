using System;
using System.Collections.Generic;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.SkillStates;

public static class StateTime
{
    public static LocalizedText SelectIconText(TimeSpan timeLeft)
    {
        if (timeLeft.TotalHours >= 1d)
        {
            return Text("state-icon.hours", ["hours"], (int)timeLeft.TotalHours);
        }

        return timeLeft.TotalMinutes >= 1d
            ? Text("state-icon.minutes", ["minutes"], (int)timeLeft.TotalMinutes)
            : Text("state-icon.seconds", ["seconds"], (int)timeLeft.TotalSeconds);
    }

    public static LocalizedText SelectTooltipText(int level, TimeSpan? timeLeft)
    {
        if (timeLeft is not { } left)
        {
            return Text("state-icon.tooltip.no-time-limit", ["level"], level);
        }

        return left.TotalHours >= 1d
            ? Text("state-icon.tooltip.hours-left", ["level", "hours", "minutes"], level, (int)left.TotalHours,
                left.Minutes)
            : Text("state-icon.tooltip.minutes-left", ["level", "minutes", "seconds"], level, (int)left.TotalMinutes,
                left.Seconds);
    }

    private static LocalizedText Text(string key, string[] names, params int[] values)
    {
        var arguments = new Dictionary<string, object>();

        for (var index = 0; index < names.Length; index++)
        {
            arguments[names[index]] = values[index];
        }

        return new LocalizedText(key, arguments);
    }
}
