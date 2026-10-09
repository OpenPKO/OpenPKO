using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Hud;
using Top.Client.Features.Party;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Hud;

[TestSuite]
[RequireGodotRuntime]
public class HudStyleTests
{
    private const string PlayerFramePath = "res://Features/Hud/PlayerFrame.tscn";

    private const string PartyFramePath = "res://Features/Hud/PartyFrame.tscn";

    private const string FairyFramePath = "res://Features/Hud/FairyFrame.tscn";

    [TestCase]
    public async Task Each_derived_hud_variation_inherits_from_its_base()
    {
        var theme = await BuildNavy();
        var bases = new Dictionary<StringName, StringName>
        {
            [HudTextStyle.World] = "Label",
            [HudTextStyle.Level] = "Label",
            [HudTextStyle.PlayerName] = HudTextStyle.World,
            [HudTextStyle.PlayerNameDead] = HudTextStyle.PlayerName,
            [HudTextStyle.PartyNameDead] = HudTextStyle.PartyName,
            [HudTipStyle.Tip] = "PanelContainer",
            [HudTipStyle.Text] = "Label",
            [HudTipStyle.Key] = HudTipStyle.Text,
            [HudTipStyle.FairyHeader] = HudTipStyle.Text,
            [HudTipStyle.FairyStaminaKey] = HudTipStyle.Key,
            [HudTipStyle.FairyGrowthKey] = HudTipStyle.Key,
            [HudFrameBackgroundStyle.FrameBackground] = "Control",
            [HudFrameBackgroundStyle.PlayerFrameBackground] = HudFrameBackgroundStyle.FrameBackground,
            [HudFrameBackgroundStyle.PartyFrameBackground] = HudFrameBackgroundStyle.PlayerFrameBackground,
            [HudFrameBackgroundStyle.FairyFrameBackground] = HudFrameBackgroundStyle.FrameBackground,
            [HudFrameBackgroundStyle.FairyFrameBackgroundFullGrowth] = HudFrameBackgroundStyle.FrameBackground,
            [HudBarStyle.HealthBar] = "Control",
            [HudBarStyle.PartyHealthBar] = HudBarStyle.HealthBar,
            [HudBarStyle.ManaBar] = "Control",
            [HudBarStyle.PartyManaBar] = HudBarStyle.ManaBar,
            [HudBarStyle.FairyGrowthBar] = "Control",
            [HudBarStyle.FairyGrowthBarFullGrowth] = HudBarStyle.FairyGrowthBar,
            [PortraitRingStyle.HaloOf(HudFrameKind.Player, PortraitRingState.Normal)] = "Panel",
            [PortraitRingStyle.HaloOf(HudFrameKind.Player, PortraitRingState.Leader)] =
                PortraitRingStyle.HaloOf(HudFrameKind.Player, PortraitRingState.Normal),
            [PortraitRingStyle.DiscOf(HudFrameKind.Party, PortraitRingState.Dead)] =
                PortraitRingStyle.DiscOf(HudFrameKind.Party, PortraitRingState.Normal),
            [InviteCardStyle.Card] = "Panel",
            [InviteCardStyle.Strip] = "PanelContainer",
            [InviteCardStyle.AcceptButton] = "Button",
            [InviteCardStyle.DeclineButton] = "Button"
        };

        foreach (var variation in bases)
        {
            AssertThat(theme.GetTypeVariationBase(variation.Key))
                .OverrideFailureMessage($"{variation.Key} does not derive from {variation.Value}")
                .IsEqual(variation.Value);
        }
    }

    [TestCase]
    public async Task Each_base_hud_label_is_a_complete_label()
    {
        var theme = await BuildNavy();
        var labels = new[]
        {
            HudTextStyle.Level, HudTipStyle.Text, InviteCardStyle.PartyLabel, InviteCardStyle.Seconds,
            InviteCardStyle.Name, InviteCardStyle.Text
        };

        foreach (var label in labels)
        {
            AssertThat(theme.GetFontList(label)).OverrideFailureMessage($"{label} has no font").Contains("font");
            AssertThat(theme.GetFontSizeList(label)).OverrideFailureMessage($"{label} has no font size")
                .Contains("font_size");
            AssertThat(theme.HasColor("font_color", label)).OverrideFailureMessage($"{label} has no colour").IsTrue();
        }
    }

    [TestCase]
    public async Task An_invite_button_pressed_under_the_pointer_keeps_its_hover_style()
    {
        var theme = await BuildNavy();

        foreach (var button in new[] { InviteCardStyle.AcceptButton, InviteCardStyle.DeclineButton })
        {
            AssertThat(theme.GetStylebox("hover_pressed", button)).IsSame(theme.GetStylebox("hover", button));
            AssertThat(theme.GetColor("font_hover_pressed_color", button))
                .IsEqual(theme.GetColor("font_color", button));
        }
    }

    [TestCase]
    public async Task The_invite_and_portrait_shadows_take_their_size_from_the_theme()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var invite = (StyleBoxFlat)theme.GetStylebox("panel", InviteCardStyle.CardShadow);
        var player = (StyleBoxFlat)theme.GetStylebox("panel",
            PortraitRingStyle.HaloOf(HudFrameKind.Player, PortraitRingState.Normal));
        var party = (StyleBoxFlat)theme.GetStylebox("panel",
            PortraitRingStyle.HaloOf(HudFrameKind.Party, PortraitRingState.Normal));

        AssertThat(invite.ShadowSize).IsEqual(loaded!.Theme.Get(ThemeRegistry.HudInviteShadow).Size);
        AssertThat(player.ShadowSize).IsEqual(loaded.Theme.Get(ThemeRegistry.HudPortraitShadow).Size);
        AssertThat(party.ShadowOffset).IsEqual(loaded.Theme.Get(ThemeRegistry.HudPartyPortraitShadow).Offset);
    }

    [TestCase]
    public async Task A_hud_frame_background_has_a_gradient_that_fades_out_to_the_right()
    {
        var theme = await BuildNavy();

        foreach (var background in new[]
                 {
                     HudFrameBackgroundStyle.PlayerFrameBackground,
                     HudFrameBackgroundStyle.PartyFrameBackground,
                     HudFrameBackgroundStyle.FairyFrameBackground,
                     HudFrameBackgroundStyle.FairyFrameBackgroundFullGrowth
                 })
        {
            var control = AutoFree(new Control { Theme = theme, ThemeTypeVariation = background })!;

            ((SceneTree)Engine.GetMainLoop()).Root.AddChild(control);

            var gradient = ((GradientTexture1D)control.GetThemeIcon("gradient")).Gradient;

            AssertThat(gradient.GetColor(gradient.GetPointCount() - 1).A).IsEqual(0f);
            AssertThat(gradient.GetColor(0).A).IsGreater(0f);
        }
    }

    [TestCase]
    public async Task A_dead_portrait_ring_uses_the_dead_colours_and_a_leader_ring_uses_the_accent()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var ring = AddScene<PortraitRing>(PlayerFramePath, "Portrait", theme);

        ring.State = PortraitRingState.Dead;

        AssertThat(((StyleBoxFlat)ring.Disc.GetThemeStylebox("panel")).BgColor)
            .IsEqual(loaded!.Theme.Get(ThemeRegistry.HudPortraitBackgroundDead));
        AssertThat(((StyleBoxFlat)ring.Halo.GetThemeStylebox("panel")).BgColor.A).IsEqual(0f);

        ring.State = PortraitRingState.Leader;

        AssertThat(((StyleBoxFlat)ring.Disc.GetThemeStylebox("panel")).BorderColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.HudAccent));

        ring.State = PortraitRingState.Normal;

        AssertThat(((StyleBoxFlat)ring.Disc.GetThemeStylebox("panel")).BorderColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.HudPortraitBorder));
    }

    [TestCase]
    public async Task A_party_portrait_ring_is_smaller_than_a_player_portrait_ring()
    {
        var theme = await BuildNavy();
        var player = AddScene<PortraitRing>(PlayerFramePath, "Portrait", theme);
        var party = AddScene<PortraitRing>(PartyFramePath, "Portrait", theme);

        AssertThat(party.Kind).IsEqual(HudFrameKind.Party);
        AssertThat(((StyleBoxFlat)party.Halo.GetThemeStylebox("panel")).CornerRadiusTopLeft)
            .IsLess(((StyleBoxFlat)player.Halo.GetThemeStylebox("panel")).CornerRadiusTopLeft);
    }

    [TestCase]
    public async Task A_dead_name_label_uses_the_dead_colour()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var name = AddScene<HudNameLabel>(PlayerFramePath, "Column/NameMargin/NameLine/Name", theme);

        AssertThat(name.GetThemeColor("font_color")).IsEqual(loaded!.Theme.Get(ThemeRegistry.HudText));

        name.IsDead = true;

        AssertThat(name.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.HudTextDead));
    }

    [TestCase]
    public async Task A_full_fairy_growth_bar_and_glow_use_the_growth_full_colour()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var bar = AddScene<FairyGrowthBar>(FairyFramePath, "Row/Bars/Growth", theme);

        AssertThat(bar.GetThemeColor("fill")).IsEqual(loaded!.Theme.Get(ThemeRegistry.HudGrowth));

        bar.IsFull = true;

        AssertThat(bar.GetThemeColor("fill")).IsEqual(loaded.Theme.Get(ThemeRegistry.HudGrowthFull));
    }

    [TestCase]
    public async Task A_full_fairy_orb_glow_changes_its_style()
    {
        var theme = await BuildNavy();
        var glow = AddScene<FairyOrbGlow>(FairyFramePath, "Row/Orb/Glow", theme);
        var normal = glow.GetThemeStylebox("panel");

        glow.IsFull = true;

        AssertThat(glow.GetThemeStylebox("panel")).IsNotSame(normal);
        AssertThat(glow.ThemeTypeVariation).IsEqual(FairyOrbStyle.GlowFullGrowth);
    }

    [TestCase]
    public async Task The_health_bar_reads_its_tier_colours_from_the_theme()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var bar = AddScene<HealthBar>(PlayerFramePath, "Column/HealthBar", theme);

        AssertThat(bar.GetThemeColor("high")).IsEqual(loaded!.Theme.Get(ThemeRegistry.HudHealthHigh));
        AssertThat(bar.GetThemeColor("middle")).IsEqual(loaded.Theme.Get(ThemeRegistry.HudHealthMiddle));
        AssertThat(bar.GetThemeColor("low")).IsEqual(loaded.Theme.Get(ThemeRegistry.HudHealthLow));
        AssertThat(bar.GetThemeConstant("bevel")).IsGreater(0);
    }

    private static async Task<Theme> BuildNavy()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);

        return ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
    }

    private static T AddScene<T>(string scenePath, string nodePath, Theme theme)
        where T : Node
    {
        var scene = AutoFree(GD.Load<PackedScene>(scenePath).Instantiate<Control>())!;

        scene.Theme = theme;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(scene);

        return scene.GetNode<T>(nodePath);
    }
}
