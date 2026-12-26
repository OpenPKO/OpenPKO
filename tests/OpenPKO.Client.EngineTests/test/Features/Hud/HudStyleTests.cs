using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Hud;

[TestSuite]
[RequireGodotRuntime]
public class HudStyleTests
{
    private const string PlayerFramePath = "res://Features/Hud/PlayerFrame.tscn";

    private const string FairyFramePath = "res://Features/Hud/FairyFrame.tscn";

    [TestCase]
    public void Each_base_hud_label_is_a_complete_label()
    {
        var theme = TestTheme.Navy;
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
            AssertThat(theme.HasColor("font_color", label)).OverrideFailureMessage($"{label} has no color").IsTrue();
        }
    }

    [TestCase]
    public void An_invite_button_pressed_under_the_pointer_keeps_its_hover_style()
    {
        var theme = TestTheme.Navy;

        foreach (var button in new[] { InviteCardStyle.AcceptButton, InviteCardStyle.DeclineButton })
        {
            AssertThat(theme.GetStylebox("hover_pressed", button)).IsSame(theme.GetStylebox("hover", button));
            AssertThat(theme.GetColor("font_hover_pressed_color", button))
                .IsEqual(theme.GetColor("font_color", button));
        }
    }

    [TestCase]
    public void A_dead_portrait_ring_uses_the_dead_colors_and_a_leader_ring_uses_the_accent()
    {
        var loaded = TestTheme.LoadedNavy;
        var ring = AddScene<PortraitRing>(PlayerFramePath, "Portrait");

        ring.State = PortraitRingState.Dead;

        AssertThat(((StyleBoxFlat)ring.Disc.GetThemeStylebox("panel")).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.HudPortraitBackgroundDead));
        AssertThat(((StyleBoxFlat)ring.Halo.GetThemeStylebox("panel")).BgColor.A).IsEqual(0f);

        ring.State = PortraitRingState.Leader;

        AssertThat(((StyleBoxFlat)ring.Disc.GetThemeStylebox("panel")).BorderColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.HudAccent));

        ring.State = PortraitRingState.Normal;

        AssertThat(((StyleBoxFlat)ring.Disc.GetThemeStylebox("panel")).BorderColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.HudPortraitBorder));
    }

    [TestCase]
    public void A_dead_name_label_uses_the_dead_color()
    {
        var loaded = TestTheme.LoadedNavy;
        var name = AddScene<HudNameLabel>(PlayerFramePath, "Column/NameMargin/NameLine/Name");

        AssertThat(name.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.HudText));

        name.IsDead = true;

        AssertThat(name.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.HudTextDead));
    }

    [TestCase]
    public void A_full_fairy_growth_bar_uses_the_growth_full_color()
    {
        var loaded = TestTheme.LoadedNavy;
        var bar = AddScene<FairyGrowthBar>(FairyFramePath, "Row/Bars/Growth");

        AssertThat(bar.GetThemeColor("fill")).IsEqual(loaded.Theme.Get(ThemeRegistry.FairyGrowth));

        bar.IsFull = true;

        AssertThat(bar.GetThemeColor("fill")).IsEqual(loaded.Theme.Get(ThemeRegistry.FairyGrowthFull));
    }

    private static T AddScene<T>(string scenePath, string nodePath)
        where T : Node
    {
        var scene = AutoFree(GD.Load<PackedScene>(scenePath).Instantiate<Control>())!;

        scene.Theme = TestTheme.Navy;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(scene);

        return scene.GetNode<T>(nodePath);
    }
}
