using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Guild;

[TestSuite]
[RequireGodotRuntime]
public class VaultGoldActionsTests
{
    private const string ActionsPath = "res://Features/Guild/VaultGoldActions.tscn";

    private const uint PlayerId = 22;

    private const GuildPermissions EachVaultPermission =
        GuildPermissions.ViewVault | GuildPermissions.Deposit | GuildPermissions.Take;

    private GuildMemberList _members = null!;

    private ManualTimeProvider _time = null!;

    private Vault _vault = null!;

    private List<int> _deposits = null!;

    private List<int> _withdrawals = null!;

    [BeforeTest]
    public void CreateVault()
    {
        _members = new GuildMemberList();
        _time = new ManualTimeProvider();
        _vault = new Vault(_members, PlayerId, _time);
        _deposits = [];
        _withdrawals = [];
        ChangePermission(EachVaultPermission);
        ChangeVaultGold(12_480_000);
    }

    [TestCase(GuildPermissions.ViewVault, false, false)]
    [TestCase(GuildPermissions.ViewVault | GuildPermissions.Deposit, true, false)]
    [TestCase(GuildPermissions.ViewVault | GuildPermissions.Take, false, true)]
    [TestCase(EachVaultPermission, true, true)]
    public void Each_button_shows_only_with_its_permission(GuildPermissions permission, bool isDepositShown,
        bool isWithdrawalShown)
    {
        ChangePermission(permission);

        var actions = AddActions(3_200_000);

        AssertThat(actions.DepositButton.Visible).IsEqual(isDepositShown);
        AssertThat(actions.WithdrawButton.Visible).IsEqual(isWithdrawalShown);
    }

    [TestCase(0L, 500L, "You have no gold", "")]
    [TestCase(5L, 0L, "", "The vault has no gold")]
    [TestCase(2_000_000_000L, 500L, "", "You can't carry more gold")]
    [TestCase(5L, 500L, "", "")]
    public void A_button_with_the_limit_0_is_disabled_with_its_reason(long playerGold, long vaultGold,
        string depositReason, string withdrawalReason)
    {
        ChangeVaultGold(vaultGold);

        var actions = AddActions(playerGold);

        AssertThat(actions.DepositButton.TooltipText).IsEqual(depositReason);
        AssertThat(actions.DepositButton.Disabled).IsEqual(depositReason.Length > 0);
        AssertThat(actions.WithdrawButton.TooltipText).IsEqual(withdrawalReason);
        AssertThat(actions.WithdrawButton.Disabled).IsEqual(withdrawalReason.Length > 0);
    }

    [TestCase]
    public void With_unknown_vault_gold_the_withdrawal_is_disabled_with_no_reason()
    {
        _vault.Clear();

        var actions = AddActions(5);

        AssertThat(actions.DepositButton.Disabled).IsFalse();
        AssertThat(actions.WithdrawButton.Disabled).IsTrue();
        AssertThat(actions.WithdrawButton.TooltipText).IsEmpty();
    }

    [TestCase]
    public void The_deposit_question_starts_at_0_and_has_the_gold_of_the_player_as_its_limit()
    {
        var actions = AddActions(3_200_000);
        var popup = actions.QuantityPopup;

        Press(actions.DepositButton);

        AssertThat(popup.Frame.Title).IsEqual("Deposit gold");
        AssertThat(popup.MessageLabel.Text).IsEqual("Deposit how much gold? You have 3,200,000.");
        AssertThat(popup.QuantityEdit.Text).IsEqual("0");
        AssertThat(popup.ConfirmButton.Text).IsEqual("Deposit");
        AssertThat(popup.ConfirmButton.Disabled).IsTrue();

        TypeGold(actions, "9999999");

        AssertThat(popup.QuantityEdit.Text).IsEqual("3200000");

        Press(popup.ConfirmButton);

        AssertThat(_deposits).ContainsExactly(3_200_000);
    }

    [TestCase]
    public void The_withdrawal_question_starts_at_0_and_names_the_vault_gold()
    {
        var actions = AddActions(1_999_000_000);
        var popup = actions.QuantityPopup;

        Press(actions.WithdrawButton);

        AssertThat(popup.Frame.Title).IsEqual("Withdraw gold");
        AssertThat(popup.MessageLabel.Text).IsEqual("Withdraw how much gold? The vault has 12,480,000.");
        AssertThat(popup.QuantityEdit.Text).IsEqual("0");
        AssertThat(popup.ConfirmButton.Text).IsEqual("Withdraw");
        AssertThat(popup.ConfirmButton.Disabled).IsTrue();

        TypeGold(actions, "12480000");
        Press(popup.ConfirmButton);

        AssertThat(_withdrawals).ContainsExactly(1_000_000);
    }

    [TestCase]
    public void An_open_question_follows_the_limit_and_closes_at_the_limit_0()
    {
        var actions = AddActions(0);
        var popup = actions.QuantityPopup;

        Press(actions.WithdrawButton);
        TypeGold(actions, "9000");
        ChangeVaultGold(4_000);
        actions.ShowVault(_vault);

        AssertThat(popup.Visible).IsTrue();
        AssertThat(popup.MessageLabel.Text).IsEqual("Withdraw how much gold? The vault has 4,000.");
        AssertThat(popup.QuantityEdit.Text).IsEqual("4000");

        ChangeVaultGold(0);
        actions.ShowVault(_vault);

        AssertThat(popup.Visible).IsFalse();
        AssertThat(actions.WithdrawButton.Disabled).IsTrue();
    }

    [TestCase]
    public void A_change_of_the_gold_of_the_player_changes_the_buttons_and_the_open_question()
    {
        var actions = AddActions(3_200_000);
        var popup = actions.QuantityPopup;

        Press(actions.DepositButton);
        TypeGold(actions, "9000");
        actions.SetPlayer(BuildPlayer(500));

        AssertThat(popup.QuantityEdit.Text).IsEqual("500");

        actions.SetPlayer(BuildPlayer(0));

        AssertThat(popup.Visible).IsFalse();
        AssertThat(actions.DepositButton.TooltipText).IsEqual("You have no gold");
    }

    [TestCase]
    public void A_lost_permission_closes_the_open_question()
    {
        var actions = AddActions(3_200_000);

        Press(actions.DepositButton);
        ChangePermission(GuildPermissions.ViewVault | GuildPermissions.Take);
        actions.ShowVault(_vault);

        AssertThat(actions.QuantityPopup.Visible).IsFalse();
        AssertThat(actions.DepositButton.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_wait_disables_both_buttons_counts_down_and_closes_the_open_question()
    {
        var actions = AddActions(3_200_000);

        Press(actions.DepositButton);
        _vault.DepositGold(1, 3_200_000);
        await ISceneRunner.SyncProcessFrame;

        AssertThat(actions.QuantityPopup.Visible).IsFalse();
        AssertThat(actions.DepositButton.Disabled).IsTrue();
        AssertThat(actions.WithdrawButton.Disabled).IsTrue();
        AssertThat(actions.DepositButton.TooltipText).IsEqual("Wait 3 s");
        AssertThat(actions.WithdrawButton.TooltipText).IsEqual("Wait 3 s");

        _time.Advance(TimeSpan.FromSeconds(1.5));
        await ISceneRunner.SyncProcessFrame;

        AssertThat(actions.WithdrawButton.TooltipText).IsEqual("Wait 2 s");

        _time.Advance(TimeSpan.FromSeconds(1.5));
        await ISceneRunner.SyncProcessFrame;

        AssertThat(actions.DepositButton.Disabled).IsFalse();
        AssertThat(actions.WithdrawButton.Disabled).IsFalse();
        AssertThat(actions.WithdrawButton.TooltipText).IsEmpty();
    }

    private void ChangePermission(GuildPermissions permission)
    {
        _members.ReceivePage(new GuildMemberPageReceivedEvent(0, new GuildHeader(5, "Crew", 4),
            [new GuildMember(PlayerId, "Anne", "Champion", 40, true, permission)], true));
    }

    private void ChangeVaultGold(long gold)
    {
        _vault.ChangeGold(new VaultGoldChangedEvent(gold));
    }

    private static void Press(Button button)
    {
        button.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static void TypeGold(VaultGoldActions actions, string text)
    {
        var edit = actions.QuantityPopup.QuantityEdit;

        edit.Text = text;
        edit.EmitSignal(LineEdit.SignalName.TextChanged, text);
    }

    private static CharacterState BuildPlayer(long gold)
    {
        return new CharacterState(PlayerId, CharacterControlType.Player, 1, "Anne", System.Numerics.Vector2.Zero, 0, 0,
            0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, gold, 0f, null, null, PlayerId,
            "Anne");
    }

    private VaultGoldActions AddActions(long playerGold)
    {
        var actions = GD.Load<PackedScene>(ActionsPath).Instantiate<VaultGoldActions>();

        actions.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(actions);
        actions.Setup(new Localizer("en"));
        actions.SetPlayer(BuildPlayer(playerGold));
        actions.ShowVault(_vault);
        actions.DepositRequested += gold => _deposits.Add(gold);
        actions.WithdrawalRequested += gold => _withdrawals.Add(gold);

        return AutoFree(actions)!;
    }
}
