using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Hud;

public static class HudBarStyle
{
    public static readonly StringName HealthBar = "HudHealthBar";

    public static readonly StringName PartyHealthBar = "HudPartyHealthBar";

    public static readonly StringName ManaBar = "HudManaBar";

    public static readonly StringName PartyManaBar = "HudPartyManaBar";

    public static readonly StringName ExperienceLine = "HudExperienceLine";

    public static readonly StringName FairyStaminaBar = "HudFairyStaminaBar";

    public static readonly StringName FairyGrowthBar = "HudFairyGrowthBar";

    public static readonly StringName FairyGrowthBarFullGrowth = "HudFairyGrowthBarFullGrowth";

    public static readonly StringName TrackName = "track";

    public static readonly StringName FillName = "fill";

    public static readonly StringName HighlightName = "highlight";

    public static readonly StringName BevelName = "bevel";

    public static readonly StringName HighlightHeightName = "highlight_height";

    public static readonly StringName HoverMarginName = "hover_margin";

    public static readonly StringName HighName = "high";

    public static readonly StringName MiddleName = "middle";

    public static readonly StringName LowName = "low";

    public static readonly StringName TrailName = "trail";

    public static readonly StringName GlowName = "glow";

    private const int None = 0;

    private const int HealthBevel = 10;

    private const int HealthHighlightHeight = 4;

    private const int HealthHoverMargin = 3;

    private const int HealthGlowSize = 5;

    private const int PartyHealthBevel = 5;

    private const int ManaBevel = 5;

    private const int ManaHoverMargin = 3;

    private const int PartyManaBevel = 3;

    private const int FairyBevel = 3;

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        var track = context.Get(ThemeRegistry.HudBarTrack);
        var glow = context.Get(ThemeRegistry.HudBarGlow);

        theme.SetTypeVariation(HealthBar, ControlType);
        theme.SetColor(HighName, HealthBar, context.Get(ThemeRegistry.HealthHigh));
        theme.SetColor(MiddleName, HealthBar, context.Get(ThemeRegistry.HealthMiddle));
        theme.SetColor(LowName, HealthBar, context.Get(ThemeRegistry.HealthLow));
        theme.SetColor(TrailName, HealthBar, context.Get(ThemeRegistry.HudBarTrail));
        theme.SetColor(TrackName, HealthBar, track);
        theme.SetColor(HighlightName, HealthBar, context.Get(ThemeRegistry.HudBarHighlight));
        theme.SetConstant(BevelName, HealthBar, HealthBevel);
        theme.SetConstant(HighlightHeightName, HealthBar, HealthHighlightHeight);
        theme.SetConstant(HoverMarginName, HealthBar, HealthHoverMargin);
        theme.SetStylebox(GlowName, HealthBar, new StyleBoxFlat
        {
            BgColor = new Color(glow, 0f),
            ShadowColor = glow,
            ShadowSize = HealthGlowSize
        });

        theme.SetTypeVariation(PartyHealthBar, HealthBar);
        theme.SetConstant(BevelName, PartyHealthBar, PartyHealthBevel);
        theme.SetConstant(HighlightHeightName, PartyHealthBar, None);
        theme.SetConstant(HoverMarginName, PartyHealthBar, None);

        theme.SetTypeVariation(ManaBar, ControlType);
        theme.SetColor(FillName, ManaBar, context.Get(ThemeRegistry.Mana));
        theme.SetColor(TrackName, ManaBar, track);
        theme.SetConstant(BevelName, ManaBar, ManaBevel);
        theme.SetConstant(HoverMarginName, ManaBar, ManaHoverMargin);

        theme.SetTypeVariation(PartyManaBar, ManaBar);
        theme.SetConstant(BevelName, PartyManaBar, PartyManaBevel);
        theme.SetConstant(HoverMarginName, PartyManaBar, None);

        theme.SetTypeVariation(ExperienceLine, ControlType);
        theme.SetColor(FillName, ExperienceLine, context.Get(ThemeRegistry.Experience));
        theme.SetColor(TrackName, ExperienceLine, context.Get(ThemeRegistry.HudBarTrackExperience));
        theme.SetConstant(BevelName, ExperienceLine, None);

        theme.SetTypeVariation(FairyStaminaBar, ControlType);
        theme.SetColor(FillName, FairyStaminaBar, context.Get(ThemeRegistry.FairyStamina));
        theme.SetColor(TrackName, FairyStaminaBar, track);
        theme.SetConstant(BevelName, FairyStaminaBar, FairyBevel);

        theme.SetTypeVariation(FairyGrowthBar, ControlType);
        theme.SetColor(FillName, FairyGrowthBar, context.Get(ThemeRegistry.FairyGrowth));
        theme.SetColor(TrackName, FairyGrowthBar, track);
        theme.SetConstant(BevelName, FairyGrowthBar, FairyBevel);

        theme.SetTypeVariation(FairyGrowthBarFullGrowth, FairyGrowthBar);
        theme.SetColor(FillName, FairyGrowthBarFullGrowth, context.Get(ThemeRegistry.FairyGrowthFull));
    }
}
