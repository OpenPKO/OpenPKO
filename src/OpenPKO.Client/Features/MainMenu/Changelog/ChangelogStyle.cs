using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public static class ChangelogStyle
{
    public static readonly StringName Row = "ChangelogRow";

    public static readonly StringName RowName = "ChangelogRowName";

    public static readonly StringName RowReleaseDate = "ChangelogRowReleaseDate";

    public static readonly StringName VersionName = "ChangelogVersionName";

    public static readonly StringName Entry = "ChangelogEntry";

    public static readonly StringName EntryBullet = "ChangelogEntryBullet";

    public static readonly StringName LabelColorName = "label_color";

    public static readonly StringName ProgramNameColorName = "program_name_color";

    public static readonly StringName LinkColorName = "link_color";

    private const int RowNameFontSize = 16;

    private const int RowReleaseDateFontSize = 11;

    private const int VersionNameFontSize = 24;

    private const int EntryFontSize = 16;

    private const int EntryLineSpacing = 5;

    private const int EntryIndent = Spacing.Space16;

    private const int ProgramNameFontSize = 14;

    public static void Build(Theme theme, ThemeContext context)
    {
        AddRow(theme, context);

        LabelStyleFactory.Add(theme, VersionName, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), VersionNameFontSize);

        AddEntry(theme, context);
    }

    private static void AddRow(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);
        var background = context.Get(ThemeRegistry.ControlBackgroundHover);

        theme.SetTypeVariation(Row, PressablePanelStyle.PressablePanel);
        theme.SetStylebox(PressablePanelStyle.HoverName, Row, StyleBoxFactory.CreateFlat(background, radius));
        theme.SetStylebox(PressablePanelStyle.PressedName, Row,
            StyleBoxFactory.CreateBordered(background, context.Get(ThemeRegistry.FocusRing),
                context.Get(ThemeRegistry.FocusRingWidth), radius));

        LabelStyleFactory.Add(theme, RowName, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), RowNameFontSize);
        LabelStyleFactory.Add(theme, RowReleaseDate, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), RowReleaseDateFontSize);
    }

    private static void AddEntry(Theme theme, ThemeContext context)
    {
        var font = context.Get(ThemeRegistry.Body, FontWeight.Regular);
        var box = StyleBoxFactory.CreateEmpty();

        box.ContentMarginLeft = EntryIndent;

        RichTextLabelStyleFactory.Add(theme, Entry, context.Get(ThemeRegistry.TextSecondary), font, EntryFontSize);
        theme.SetStylebox("normal", Entry, box);
        theme.SetConstant("line_separation", Entry, EntryLineSpacing);
        theme.SetFont("bold_font", Entry, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("bold_font_size", Entry, EntryFontSize);
        theme.SetFont("mono_font", Entry, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("mono_font_size", Entry, ProgramNameFontSize);

        theme.SetColor(LabelColorName, Entry, context.Get(ThemeRegistry.AccentText));
        theme.SetColor(ProgramNameColorName, Entry, context.Get(ThemeRegistry.TextPrimary));
        theme.SetColor(LinkColorName, Entry, context.Get(ThemeRegistry.TextLink));

        LabelStyleFactory.Add(theme, EntryBullet, context.Get(ThemeRegistry.TextTertiary), font, EntryFontSize);
    }
}
