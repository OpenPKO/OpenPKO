using System;
using System.Collections.Generic;
using Godot;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Hud;

public static class ExperienceText
{
    public static void SetExperience(HudBar line, Label label, Localizer localizer, long experience, long levelThreshold,
        long nextLevelThreshold)
    {
        var span = nextLevelThreshold - levelThreshold;

        if (span <= 0)
        {
            line.Ratio = 1f;
            localizer.Bind(label, Label.PropertyName.Text, "hud.experience.maximum");

            return;
        }

        var ratio = Math.Clamp((double)(experience - levelThreshold) / span, 0.0, 1.0);
        var percent = Math.Floor(ratio * 10000.0) / 100.0;

        line.Ratio = (float)ratio;
        localizer.Bind(label, Label.PropertyName.Text, "hud.experience.percent",
            () => new Dictionary<string, object> { ["percent"] = percent });
    }
}
