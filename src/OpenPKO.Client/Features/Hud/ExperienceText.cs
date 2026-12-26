using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Hud;

public static class ExperienceText
{
    public static void SetExperience(HudBar line, Label label, Localizer localizer, long experience, long levelThreshold,
        long nextLevelThreshold)
    {
        var span = nextLevelThreshold - levelThreshold;

        line.Ratio = span <= 0 ? 1f : (float)RatioOf(experience, levelThreshold, span);
        SetExperience(label, localizer, experience, levelThreshold, nextLevelThreshold);
    }

    public static void SetExperience(Label label, Localizer localizer, long experience, long levelThreshold,
        long nextLevelThreshold)
    {
        var span = nextLevelThreshold - levelThreshold;

        if (span <= 0)
        {
            localizer.Bind(label, Label.PropertyName.Text, "hud.experience.maximum");

            return;
        }

        var percent = Math.Floor(RatioOf(experience, levelThreshold, span) * 10000.0) / 100.0;

        localizer.Bind(label, Label.PropertyName.Text, "hud.experience.percent",
            () => new Dictionary<string, object> { ["percent"] = percent });
    }

    private static double RatioOf(long experience, long levelThreshold, long span)
    {
        return Math.Clamp((double)(experience - levelThreshold) / span, 0.0, 1.0);
    }
}
