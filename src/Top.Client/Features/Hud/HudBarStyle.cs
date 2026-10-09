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
        var glow = context.Get(ThemeRegistry.HudHealthGlow);

        theme.SetTypeVariation(HealthBar, ControlType);
        theme.SetColor("high", HealthBar, context.Get(ThemeRegistry.HudHealthHigh));
        theme.SetColor("middle", HealthBar, context.Get(ThemeRegistry.HudHealthMiddle));
        theme.SetColor("low", HealthBar, context.Get(ThemeRegistry.HudHealthLow));
        theme.SetColor("trail", HealthBar, context.Get(ThemeRegistry.HudHealthTrail));
        theme.SetColor("track", HealthBar, track);
        theme.SetColor("highlight", HealthBar, context.Get(ThemeRegistry.HudBarHighlight));
        theme.SetConstant("bevel", HealthBar, HealthBevel);
        theme.SetConstant("highlight_height", HealthBar, HealthHighlightHeight);
        theme.SetConstant("hover_margin", HealthBar, HealthHoverMargin);
        theme.SetStylebox("glow", HealthBar, new StyleBoxFlat
        {
            BgColor = new Color(glow, 0f),
            ShadowColor = glow,
            ShadowSize = HealthGlowSize
        });

        theme.SetTypeVariation(PartyHealthBar, HealthBar);
        theme.SetConstant("bevel", PartyHealthBar, PartyHealthBevel);
        theme.SetConstant("highlight_height", PartyHealthBar, None);
        theme.SetConstant("hover_margin", PartyHealthBar, None);

        theme.SetTypeVariation(ManaBar, ControlType);
        theme.SetColor("fill", ManaBar, context.Get(ThemeRegistry.HudMana));
        theme.SetColor("track", ManaBar, track);
        theme.SetConstant("bevel", ManaBar, ManaBevel);
        theme.SetConstant("hover_margin", ManaBar, ManaHoverMargin);

        theme.SetTypeVariation(PartyManaBar, ManaBar);
        theme.SetConstant("bevel", PartyManaBar, PartyManaBevel);
        theme.SetConstant("hover_margin", PartyManaBar, None);

        theme.SetTypeVariation(ExperienceLine, ControlType);
        theme.SetColor("fill", ExperienceLine, context.Get(ThemeRegistry.HudExperience));
        theme.SetColor("track", ExperienceLine, context.Get(ThemeRegistry.HudBarTrackExperience));
        theme.SetConstant("bevel", ExperienceLine, None);

        theme.SetTypeVariation(FairyStaminaBar, ControlType);
        theme.SetColor("fill", FairyStaminaBar, context.Get(ThemeRegistry.HudStamina));
        theme.SetColor("track", FairyStaminaBar, track);
        theme.SetConstant("bevel", FairyStaminaBar, FairyBevel);

        theme.SetTypeVariation(FairyGrowthBar, ControlType);
        theme.SetColor("fill", FairyGrowthBar, context.Get(ThemeRegistry.HudGrowth));
        theme.SetColor("track", FairyGrowthBar, track);
        theme.SetConstant("bevel", FairyGrowthBar, FairyBevel);

        theme.SetTypeVariation(FairyGrowthBarFullGrowth, FairyGrowthBar);
        theme.SetColor("fill", FairyGrowthBarFullGrowth, context.Get(ThemeRegistry.HudGrowthFull));
    }
}
