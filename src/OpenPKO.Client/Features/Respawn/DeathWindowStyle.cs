using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Respawn;

public static class DeathWindowStyle
{
    public static readonly StringName Notice = "DeathWindowNotice";

    public static readonly StringName NoticeText = "DeathWindowNoticeText";

    private const int NoticeTextFontSize = 14;

    private const int NoticeTextLineSpacing = 4;

    private const int HorizontalContentMargin = Spacing.Space12;

    private const int VerticalContentMargin = 10;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Notice, PanelContainerType);
        theme.SetStylebox("panel", Notice, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.DeathWindowNoticeBackground), context.Get(ThemeRegistry.DeathWindowNoticeBorder),
            context.Get(ThemeRegistry.BorderWidth), context.Get(ThemeRegistry.ControlRadius), HorizontalContentMargin,
            VerticalContentMargin));

        theme.SetTypeVariation(NoticeText, LabelType);
        theme.SetFont("font", NoticeText, context.Get(ThemeRegistry.Body, FontWeight.Regular));
        theme.SetFontSize("font_size", NoticeText, NoticeTextFontSize);
        theme.SetConstant("line_spacing", NoticeText, NoticeTextLineSpacing);
    }
}
