using GdUnit4;
using Godot;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI;

[TestSuite]
[RequireGodotRuntime]
public class RoundedBorderStyleTests
{
    private static readonly StringName PanelName = "panel";

    private static readonly StringName NormalName = "normal";

    private static readonly StringName HoverName = "hover";

    private static readonly StringName LineEditType = "LineEdit";

    private static readonly StringName ButtonType = "Button";

    [TestCase]
    public void A_window_and_a_popup_frame_draw_their_border_as_a_rounded_rect_with_their_shadow()
    {
        var context = ThemeContext.FromBytes(TestTheme.LoadedNavy.Theme, TestTheme.LoadedNavy.Files);
        var window = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(PanelName, WindowStyle.Frame);
        var popup = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(PanelName, WindowStyle.ModalFrame);

        AssertThat(window.BorderColor).IsEqual(context.Get(ThemeRegistry.WindowBorder));
        AssertThat(window.BackgroundColor).IsEqual(context.Get(ThemeRegistry.WindowBackground));
        AssertThat(window.BorderWidth).IsEqual(context.Get(ThemeRegistry.BorderWidth));
        AssertThat(window.CornerRadius).IsEqual(context.Get(ThemeRegistry.WindowRadius));
        AssertThat(window.ShadowColor).IsEqual(context.Get(ThemeRegistry.WindowShadowColor));
        AssertThat(window.ShadowSize).IsEqual(context.Get(ThemeRegistry.WindowShadow).Size);
        AssertThat(popup.ShadowColor).IsEqual(context.Get(ThemeRegistry.ModalShadowColor));
        AssertThat(popup.ShadowSize).IsEqual(context.Get(ThemeRegistry.ModalShadow).Size);
    }

    [TestCase]
    public void A_field_and_a_plain_button_draw_their_border_as_a_rounded_rect_with_the_control_radius()
    {
        var context = ThemeContext.FromBytes(TestTheme.LoadedNavy.Theme, TestTheme.LoadedNavy.Files);
        var field = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(NormalName, LineEditType);
        var button = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(NormalName, ButtonType);

        AssertThat(field.BorderColor).IsEqual(context.Get(ThemeRegistry.FieldBorder));
        AssertThat(field.BackgroundColor).IsEqual(context.Get(ThemeRegistry.FieldBackground));
        AssertThat(field.CornerRadius).IsEqual(context.Get(ThemeRegistry.ControlRadius));
        AssertThat(button.BorderColor).IsEqual(context.Get(ThemeRegistry.ButtonBorder));
        AssertThat(button.CornerRadius).IsEqual(context.Get(ThemeRegistry.ControlRadius));
    }

    [TestCase]
    public void The_decline_button_of_an_invite_draws_its_border_as_a_rounded_rect_and_accept_stays_flat()
    {
        var context = ThemeContext.FromBytes(TestTheme.LoadedNavy.Theme, TestTheme.LoadedNavy.Files);
        var decline = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(NormalName, InviteCardStyle.DeclineButton);

        AssertThat(decline.BorderColor).IsEqual(context.Get(ThemeRegistry.HudBorder));
        AssertThat(decline.CornerRadius).IsEqual(context.Get(ThemeRegistry.ButtonRadius));
        AssertThat(TestTheme.Navy.GetStylebox(NormalName, InviteCardStyle.AcceptButton)).IsInstanceOf<StyleBoxFlat>();
    }

    [TestCase]
    public void The_cancel_button_of_a_trade_box_is_an_outlined_pill_that_fills_under_the_pointer()
    {
        var context = ThemeContext.FromBytes(TestTheme.LoadedNavy.Theme, TestTheme.LoadedNavy.Files);
        var rest = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(NormalName, NpcShopTradeBoxStyle.Cancel);
        var hover = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(HoverName, NpcShopTradeBoxStyle.Cancel);

        AssertThat(rest.BackgroundColor).IsEqual(Colors.Transparent);
        AssertThat(rest.BorderColor).IsEqual(context.Get(ThemeRegistry.ControlBorder));
        AssertThat(rest.CornerRadius).IsEqual(context.Get(ThemeRegistry.ButtonRadius));
        AssertThat(hover.BackgroundColor).IsEqual(context.Get(ThemeRegistry.ControlBackgroundHover));
        AssertThat(hover.BorderColor).IsEqual(context.Get(ThemeRegistry.ControlBorderHover));
    }

    [TestCase]
    public void The_confirm_button_of_a_trade_box_is_an_accent_pill_with_no_border()
    {
        var context = ThemeContext.FromBytes(TestTheme.LoadedNavy.Theme, TestTheme.LoadedNavy.Files);
        var rest = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(NormalName, NpcShopTradeBoxStyle.Confirm);
        var hover = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(HoverName, NpcShopTradeBoxStyle.Confirm);

        AssertThat(rest.BackgroundColor).IsEqual(context.Get(ThemeRegistry.AccentNormal));
        AssertThat(rest.BorderColor).IsEqual(Colors.Transparent);
        AssertThat(rest.CornerRadius).IsEqual(context.Get(ThemeRegistry.ButtonRadius));
        AssertThat(hover.BackgroundColor).IsEqual(context.Get(ThemeRegistry.AccentHover));
    }

    [TestCase]
    public void An_invite_card_draws_its_border_on_a_layer_over_its_content()
    {
        var context = ThemeContext.FromBytes(TestTheme.LoadedNavy.Theme, TestTheme.LoadedNavy.Files);
        var card = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(PanelName, InviteCardStyle.Card);
        var border = (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(PanelName, InviteCardStyle.CardBorder);

        AssertThat(card.BackgroundColor).IsEqual(context.Get(ThemeRegistry.HudInviteBackground));
        AssertThat(card.BorderWidth).IsEqual(0);
        AssertThat(border.BackgroundColor).IsEqual(Colors.Transparent);
        AssertThat(border.BorderColor).IsEqual(context.Get(ThemeRegistry.HudInviteBorder));
        AssertThat(border.BorderWidth).IsEqual(context.Get(ThemeRegistry.BorderWidth));
        AssertThat(border.CornerRadius).IsEqual(card.CornerRadius);
    }
}
