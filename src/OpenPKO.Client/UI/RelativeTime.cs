using System;
using System.Collections.Generic;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.UI;

public static class RelativeTime
{
    private const int DaysInWeek = 7;

    private const int DaysInMonth = 30;

    public static LocalizedText Describe(DateTime time, DateTime now)
    {
        int days = (now.ToLocalTime().Date - time.ToLocalTime().Date).Days;

        return days switch
        {
            <= 0 => new LocalizedText("time.today"),
            1 => new LocalizedText("time.yesterday"),
            < DaysInWeek => Count("time.days-ago", days),
            < 2 * DaysInWeek => new LocalizedText("time.last-week"),
            < DaysInMonth => Count("time.weeks-ago", days / DaysInWeek),
            < 2 * DaysInMonth => new LocalizedText("time.last-month"),
            _ => Count("time.months-ago", days / DaysInMonth)
        };
    }

    private static LocalizedText Count(string key, int count)
    {
        return new LocalizedText(key, new Dictionary<string, object> { ["count"] = count });
    }
}
