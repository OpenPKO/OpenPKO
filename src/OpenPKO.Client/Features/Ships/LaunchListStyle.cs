using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Ships;

public static class LaunchListStyle
{
    public static readonly StringName Row = "LaunchListRow";

    public static readonly StringName Thumbnail = "LaunchListThumbnail";

    public static readonly StringName Name = "LaunchListRowName";

    public static readonly StringName DisabledName = "DisabledLaunchListRowName";

    public static readonly StringName Type = "LaunchListRowType";

    public static readonly StringName Tag = "LaunchListRowTag";

    public static readonly StringName WarningTag = "WarningLaunchListRowTag";

    public static readonly StringName ErrorTag = "ErrorLaunchListRowTag";

    private const int NameFontSize = 15;

    private const int TypeFontSize = 12;

    private const int TagFontSize = 12;

    private const int TagGlyphSpacing = 1;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var rest = CreateRowStyleBox(context, ThemeRegistry.CardBackground, ThemeRegistry.BorderFaint);
        var selected = CreateRowStyleBox(context, ThemeRegistry.ControlBackgroundToggled, ThemeRegistry.FocusRing);

        theme.SetTypeVariation(Row, PressablePanelStyle.PressablePanel);
        theme.SetStylebox(PressablePanelStyle.NormalName, Row, rest);
        theme.SetStylebox(PressablePanelStyle.DisabledName, Row, rest);
        theme.SetStylebox(PressablePanelStyle.HoverName, Row,
            CreateRowStyleBox(context, ThemeRegistry.ControlBackgroundHover, ThemeRegistry.BorderFaint));
        theme.SetStylebox(PressablePanelStyle.PressedName, Row, selected);
        theme.SetStylebox(PressablePanelStyle.HoverPressedName, Row, selected);
        theme.SetStylebox(PressablePanelStyle.FocusName, Row, StyleBoxFactory.CreateEmpty());

        theme.SetTypeVariation(Thumbnail, PanelContainerType);
        theme.SetStylebox("panel", Thumbnail, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.LaunchListThumbnailBackground), context.Get(ThemeRegistry.ControlRadius)));

        LabelStyleFactory.Add(theme, Name, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), NameFontSize);
        LabelStyleFactory.AddVariant(theme, DisabledName, Name, context.Get(ThemeRegistry.TextDisabled));
        LabelStyleFactory.Add(theme, Type, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), TypeFontSize);
        LabelStyleFactory.Add(theme, Tag, context.Get(ThemeRegistry.StatusSuccess),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, TagGlyphSpacing), TagFontSize);
        LabelStyleFactory.AddVariant(theme, WarningTag, Tag, context.Get(ThemeRegistry.StatusWarning));
        LabelStyleFactory.AddVariant(theme, ErrorTag, Tag, context.Get(ThemeRegistry.StatusError));
    }

    private static StyleBoxFlat CreateRowStyleBox(ThemeContext context, ColorKey background, ColorKey border)
    {
        return StyleBoxFactory.CreateBordered(context.Get(background), context.Get(border),
            context.Get(ThemeRegistry.BorderWidth), context.Get(ThemeRegistry.RowRadius));
    }
}
