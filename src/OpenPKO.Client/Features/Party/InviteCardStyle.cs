using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Party;

public static class InviteCardStyle
{
    public static readonly StringName Card = "HudInviteCard";

    public static readonly StringName CardShadow = "HudInviteCardShadow";

    public static readonly StringName CardBorder = "HudInviteCardBorder";

    public static readonly StringName Strip = "HudInviteStrip";

    public static readonly StringName PartyLabel = "HudInvitePartyLabel";

    public static readonly StringName Seconds = "HudInviteSeconds";

    public static readonly StringName Name = "HudInviteName";

    public static readonly StringName Text = "HudInviteText";

    public static readonly StringName AcceptButton = "HudInviteAccept";

    public static readonly StringName DeclineButton = "HudInviteDecline";

    public static readonly StringName MeterBackground = "HudInviteMeterBackground";

    public static readonly StringName MeterFill = "HudInviteMeterFill";

    private const int StripMargin = Spacing.Space12;

    private const int AcceptButtonMargin = Spacing.Space16;

    private const int DeclineButtonMargin = Spacing.Space16;

    private const int LabelFontSize = 12;

    private const int NameFontSize = 16;

    private const int TextFontSize = 14;

    private const int PartyLabelGlyphSpacing = 2;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);

        theme.SetTypeVariation(Card, PanelType);
        theme.SetStylebox("panel", Card, CreateCard(context, radius));

        theme.SetTypeVariation(CardShadow, PanelType);
        theme.SetStylebox("panel", CardShadow, CreateCardShadow(context, radius));

        theme.SetTypeVariation(CardBorder, PanelType);
        theme.SetStylebox("panel", CardBorder, CreateCardBorder(context, radius));

        theme.SetTypeVariation(Strip, PanelContainerType);
        theme.SetStylebox("panel", Strip, CreateStrip(context, radius));

        LabelStyleFactory.Add(theme, PartyLabel, context.Get(ThemeRegistry.HudInviteTextSecondary),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, PartyLabelGlyphSpacing), LabelFontSize);
        LabelStyleFactory.Add(theme, Seconds, context.Get(ThemeRegistry.HudInviteTextTertiary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), LabelFontSize);
        LabelStyleFactory.Add(theme, Name, context.Get(ThemeRegistry.HudText),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), NameFontSize);
        LabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.HudInviteTextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), TextFontSize);

        BuildAcceptButton(theme, context);
        BuildDeclineButton(theme, context);

        theme.SetTypeVariation(MeterBackground, PanelType);
        theme.SetStylebox("panel", MeterBackground,
            StyleBoxFactory.CreateFlat(
                context.Get(ThemeRegistry.HudInviteMeterBackground),
                StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(MeterFill, PanelType);
        theme.SetStylebox("panel", MeterFill,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.HudInviteMeterFill), StyleBoxFactory.SquareCorner));
    }

    private static void BuildAcceptButton(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.HudAccentText);
        var rest = CreateButtonBox(context, context.Get(ThemeRegistry.HudAccent), null, AcceptButtonMargin);
        var hover = CreateButtonBox(context, context.Get(ThemeRegistry.HudAccentHover), null, AcceptButtonMargin);

        AddButton(theme, AcceptButton, text, context.Get(ThemeRegistry.Body, FontWeight.Bold), rest, hover);
    }

    private static void BuildDeclineButton(Theme theme, ThemeContext context)
    {
        var border = context.Get(ThemeRegistry.HudBorder);
        var rest = CreateButtonBox(context, Colors.Transparent, border, DeclineButtonMargin);
        var hover = CreateButtonBox(context, context.Get(ThemeRegistry.HudInviteDeclineBackgroundHover), border,
            DeclineButtonMargin);

        AddButton(theme, DeclineButton, context.Get(ThemeRegistry.HudInviteDeclineText),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), rest, hover);
    }

    private static void AddButton(Theme theme, StringName name, Color text, Font font, StyleBox rest, StyleBox hover)
    {
        theme.SetTypeVariation(name, ButtonType);

        foreach (var color in new[]
                 {
                     "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color",
                     "font_focus_color"
                 })
        {
            theme.SetColor(color, name, text);
        }

        theme.SetFont("font", name, font);
        theme.SetFontSize("font_size", name, TextFontSize);
        theme.SetStylebox("normal", name, rest);
        theme.SetStylebox("disabled", name, rest);
        theme.SetStylebox("hover", name, hover);
        theme.SetStylebox("pressed", name, hover);
        theme.SetStylebox("hover_pressed", name, hover);
        theme.SetStylebox("focus", name, StyleBoxFactory.CreateEmpty());
    }

    private static StyleBox CreateButtonBox(ThemeContext context, Color background, Color? border, int margin)
    {
        if (border is { } color)
        {
            return new RoundedRectStyleBox
            {
                BackgroundColor = background,
                BorderColor = color,
                BorderWidth = context.Get(ThemeRegistry.BorderWidth),
                CornerRadius = context.Get(ThemeRegistry.ButtonRadius),
                ContentMarginLeft = margin,
                ContentMarginRight = margin,
                ContentMarginTop = 0,
                ContentMarginBottom = 0
            };
        }

        var box = StyleBoxFactory.CreateFlat(background, context.Get(ThemeRegistry.ButtonRadius), margin);

        box.CornerDetail = StyleBoxFactory.CornerDetail;

        return box;
    }

    private static RoundedRectStyleBox CreateCard(ThemeContext context, int radius)
    {
        return new RoundedRectStyleBox
        {
            BackgroundColor = context.Get(ThemeRegistry.HudInviteBackground),
            CornerRadius = radius
        };
    }

    private static RoundedRectStyleBox CreateCardBorder(ThemeContext context, int radius)
    {
        return new RoundedRectStyleBox
        {
            BorderColor = context.Get(ThemeRegistry.HudInviteBorder),
            BorderWidth = context.Get(ThemeRegistry.BorderWidth),
            CornerRadius = radius
        };
    }

    private static StyleBoxFlat CreateCardShadow(ThemeContext context, int radius)
    {
        var shadow = context.Get(ThemeRegistry.HudInviteShadow);
        var box = StyleBoxFactory.CreateFlat(Colors.Transparent, radius);

        box.CornerDetail = StyleBoxFactory.CornerDetail;
        box.ShadowColor = context.Get(ThemeRegistry.HudShadow);
        box.ShadowSize = shadow.Size;
        box.ShadowOffset = shadow.Offset;

        return box;
    }

    private static StyleBoxFlat CreateStrip(ThemeContext context, int radius)
    {
        var box = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.HudInviteStrip), StyleBoxFactory.SquareCorner,
            StripMargin);

        box.CornerRadiusTopLeft = radius;
        box.CornerRadiusTopRight = radius;
        box.CornerDetail = StyleBoxFactory.CornerDetail;

        return box;
    }
}
