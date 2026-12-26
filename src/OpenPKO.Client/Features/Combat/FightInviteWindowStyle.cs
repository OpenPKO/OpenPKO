using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Combat;

public static class FightInviteWindowStyle
{
    public static readonly StringName Timer = "FightInviteWindowTimer";

    public static readonly StringName Versus = "FightInviteWindowVersus";

    public static readonly StringName Seconds = "FightInviteWindowSeconds";

    public static readonly StringName Level = "FightInviteWindowLevel";

    public static readonly StringName DuelLevel = "DuelFightInviteWindowLevel";

    public static readonly StringName Name = "FightInviteWindowName";

    public static readonly StringName MainCharacterName = "MainCharacterFightInviteWindowName";

    public static readonly StringName DuelName = "DuelFightInviteWindowName";

    public static readonly StringName MainCharacterDuelName = "MainCharacterDuelFightInviteWindowName";

    public static readonly StringName ClassName = "FightInviteWindowClass";

    public static readonly StringName Record = "FightInviteWindowRecord";

    public static readonly StringName TimerTrackColorName = "track_color";

    public static readonly StringName TimerFillColorName = "fill_color";

    private const int VersusFontSize = 20;

    private const int SecondsFontSize = 11;

    private const int LevelFontSize = 12;

    private const int DuelLevelFontSize = 15;

    private const int NameFontSize = 14;

    private const int DuelNameFontSize = 16;

    private const int RowFontSize = 12;

    private const int LevelCornerRadius = 3;

    private const int CapsGlyphSpacing = 1;

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        var primary = context.Get(ThemeRegistry.TextPrimary);
        var secondary = context.Get(ThemeRegistry.TextSecondary);
        var tertiary = context.Get(ThemeRegistry.TextTertiary);
        var accent = context.Get(ThemeRegistry.AccentText);
        var mono = context.Get(ThemeRegistry.Mono, FontWeight.Regular);

        theme.SetTypeVariation(Timer, ControlType);
        theme.SetColor(TimerTrackColorName, Timer, context.Get(ThemeRegistry.FightInviteWindowTimerTrack));
        theme.SetColor(TimerFillColorName, Timer, context.Get(ThemeRegistry.FightInviteWindowTimerFill));

        LabelStyleFactory.Add(theme, Versus, accent,
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, CapsGlyphSpacing), VersusFontSize);
        LabelStyleFactory.Add(theme, Seconds, tertiary, mono, SecondsFontSize);

        LabelStyleFactory.Add(theme, Level, secondary, context.Get(ThemeRegistry.Caps, FontWeight.Bold),
            LevelFontSize);
        theme.SetStylebox("normal", Level, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.FightInviteWindowLevelBackground), LevelCornerRadius));
        LabelStyleFactory.AddVariant(theme, DuelLevel, Level, fontSize: DuelLevelFontSize);

        LabelStyleFactory.Add(theme, Name, primary, context.Get(ThemeRegistry.Body, FontWeight.SemiBold),
            NameFontSize);
        LabelStyleFactory.AddVariant(theme, MainCharacterName, Name, accent);
        LabelStyleFactory.AddVariant(theme, DuelName, Name, fontSize: DuelNameFontSize);
        LabelStyleFactory.AddVariant(theme, MainCharacterDuelName, DuelName, accent);

        LabelStyleFactory.Add(theme, ClassName, secondary, context.Get(ThemeRegistry.Body, FontWeight.Regular),
            RowFontSize);
        LabelStyleFactory.Add(theme, Record, tertiary, mono, RowFontSize);
    }
}
