using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Stall;

public static class StallSignStyle
{
    public static readonly StringName Sign = "StallSign";

    public static readonly StringName HoveredSign = "HoveredStallSign";

    public static readonly StringName Name = "StallSignName";

    public static readonly StringName HighestLevelName = "HighestLevelStallSignName";

    private const int HorizontalPadding = 16;

    private const int NameFontSize = 16;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Sign, PanelContainerType);
        theme.SetStylebox("panel", Sign, CreateSignStyleBox(context, context.Get(ThemeRegistry.WindowBorder)));
        theme.SetTypeVariation(HoveredSign, Sign);
        theme.SetStylebox("panel", HoveredSign,
            CreateSignStyleBox(context, context.Get(ThemeRegistry.ButtonBorderHover)));

        LabelStyleFactory.Add(theme, Name, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Bold), NameFontSize);
        LabelStyleFactory.AddVariant(theme, HighestLevelName, Name, color: context.Get(ThemeRegistry.HudAccent));
    }

    private static RoundedRectStyleBox CreateSignStyleBox(ThemeContext context, Color border)
    {
        var shadow = context.Get(ThemeRegistry.WindowShadow);
        var box = new RoundedRectStyleBox
        {
            BackgroundColor = context.Get(ThemeRegistry.WindowBackground),
            BorderColor = border,
            BorderWidth = context.Get(ThemeRegistry.BorderWidth),
            CornerRadius = context.Get(ThemeRegistry.ControlRadius),
            ShadowColor = context.Get(ThemeRegistry.WindowShadowColor),
            ShadowSize = shadow.Size,
            ShadowOffset = shadow.Offset,
        };

        box.ContentMarginLeft = HorizontalPadding;
        box.ContentMarginRight = HorizontalPadding;

        return box;
    }
}
