using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hud;

public static class HudBarStyle
{
    public static readonly StringName HpBar = "HudHpBar";

    public static readonly StringName PartyHpBar = "HudPartyHpBar";

    public static readonly StringName SpBar = "HudSpBar";

    public static readonly StringName PartySpBar = "HudPartySpBar";

    public static readonly StringName ShipFuelBar = "HudShipFuelBar";

    public static readonly StringName ExperienceLine = "HudExperienceLine";

    public static readonly StringName FairyStaminaBar = "HudFairyStaminaBar";

    public static readonly StringName FairyGrowthBar = "HudFairyGrowthBar";

    public static readonly StringName FairyGrowthBarFullGrowth = "HudFairyGrowthBarFullGrowth";

    public static readonly StringName TrackName = "track";

    public static readonly StringName FillName = "fill";

    public static readonly StringName HighlightName = "highlight";

    public static readonly StringName HighlightHeightName = "highlight_height";

    public static readonly StringName HoverMarginName = "hover_margin";

    public static readonly StringName HighName = "high";

    public static readonly StringName MiddleName = "middle";

    public static readonly StringName LowName = "low";

    public static readonly StringName TrailName = "trail";

    private const int None = 0;

    private const int HpHighlightHeight = 4;

    private const int HpHoverMargin = 3;

    private const int SpHoverMargin = 3;

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        var track = context.Get(ThemeRegistry.HudBarTrack);

        theme.SetTypeVariation(HpBar, ControlType);
        theme.SetColor(HighName, HpBar, context.Get(ThemeRegistry.HpHigh));
        theme.SetColor(MiddleName, HpBar, context.Get(ThemeRegistry.HpMiddle));
        theme.SetColor(LowName, HpBar, context.Get(ThemeRegistry.HpLow));
        theme.SetColor(TrailName, HpBar, context.Get(ThemeRegistry.HudBarTrail));
        theme.SetColor(TrackName, HpBar, track);
        theme.SetColor(HighlightName, HpBar, context.Get(ThemeRegistry.HudBarHighlight));
        theme.SetConstant(HighlightHeightName, HpBar, HpHighlightHeight);
        theme.SetConstant(HoverMarginName, HpBar, HpHoverMargin);

        theme.SetTypeVariation(PartyHpBar, HpBar);
        theme.SetConstant(HighlightHeightName, PartyHpBar, None);
        theme.SetConstant(HoverMarginName, PartyHpBar, None);

        theme.SetTypeVariation(SpBar, ControlType);
        theme.SetColor(FillName, SpBar, context.Get(ThemeRegistry.Sp));
        theme.SetColor(TrackName, SpBar, track);
        theme.SetConstant(HoverMarginName, SpBar, SpHoverMargin);

        theme.SetTypeVariation(PartySpBar, SpBar);
        theme.SetConstant(HoverMarginName, PartySpBar, None);

        theme.SetTypeVariation(ShipFuelBar, SpBar);
        theme.SetColor(HighlightName, ShipFuelBar, context.Get(ThemeRegistry.HudBarHighlight));
        theme.SetConstant(HighlightHeightName, ShipFuelBar, HpHighlightHeight);

        theme.SetTypeVariation(ExperienceLine, ControlType);
        theme.SetColor(FillName, ExperienceLine, context.Get(ThemeRegistry.Experience));
        theme.SetColor(TrackName, ExperienceLine, context.Get(ThemeRegistry.HudBarTrackExperience));

        theme.SetTypeVariation(FairyStaminaBar, ControlType);
        theme.SetColor(FillName, FairyStaminaBar, context.Get(ThemeRegistry.FairyStamina));
        theme.SetColor(TrackName, FairyStaminaBar, track);

        theme.SetTypeVariation(FairyGrowthBar, ControlType);
        theme.SetColor(FillName, FairyGrowthBar, context.Get(ThemeRegistry.FairyGrowth));
        theme.SetColor(TrackName, FairyGrowthBar, track);

        theme.SetTypeVariation(FairyGrowthBarFullGrowth, FairyGrowthBar);
        theme.SetColor(FillName, FairyGrowthBarFullGrowth, context.Get(ThemeRegistry.FairyGrowthFull));
    }
}
