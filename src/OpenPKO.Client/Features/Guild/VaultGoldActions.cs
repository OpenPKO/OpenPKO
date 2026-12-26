using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Guild;

public partial class VaultGoldActions : HBoxContainer
{
    private Localizer _localizer = null!;

    private Vault? _vault;

    private long _playerGold;

    private int _waitSeconds;

    private GoldQuestion? _question;

    [Signal]
    public delegate void DepositRequestedEventHandler(int gold);

    [Signal]
    public delegate void WithdrawalRequestedEventHandler(int gold);

    [Export] public Button DepositButton { get; set; } = null!;

    [Export] public Button WithdrawButton { get; set; } = null!;

    [Export] public QuantityPopup QuantityPopup { get; set; } = null!;

    public override void _Ready()
    {
        DepositButton.Pressed += AskToDeposit;
        WithdrawButton.Pressed += AskToWithdraw;
        QuantityPopup.Confirmed += gold => _question?.GoldRequest(gold);
        VisibilityChanged += CloseQuestionOnHide;
    }

    public override void _Process(double delta)
    {
        if (IsVisibleInTree() && ReadWaitSeconds() != _waitSeconds)
        {
            Refresh();
        }
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void SetPlayer(CharacterState player)
    {
        if (player.Gold == _playerGold)
        {
            return;
        }

        _playerGold = player.Gold;

        Refresh();
    }

    public void ShowVault(Vault vault)
    {
        _vault = vault;

        Refresh();
    }

    private void Refresh()
    {
        if (_vault is not { } vault)
        {
            return;
        }

        _waitSeconds = ReadWaitSeconds();

        DepositButton.Visible = vault.HasDepositPermission;
        RestrictButton(DepositButton, vault.CanDeposit && vault.FindGoldDepositLimit(_playerGold) > 0,
            vault.FindGoldDepositRestrictionKey(_playerGold));
        WithdrawButton.Visible = vault.HasTakePermission;
        RestrictButton(WithdrawButton, vault.CanWithdraw && vault.FindGoldWithdrawalLimit(_playerGold) > 0,
            vault.FindGoldWithdrawalRestrictionKey(_playerGold));

        RefreshQuestion();
    }

    private int ReadWaitSeconds()
    {
        return (int)Math.Ceiling(_vault?.WaitLeft.TotalSeconds ?? 0);
    }

    private void RestrictButton(Button button, bool isAllowed, string? reasonKey)
    {
        var reason = reasonKey != null ? _localizer.Text(reasonKey) : string.Empty;

        if (_waitSeconds > 0)
        {
            reason = _localizer.Text("vault.restriction.wait",
                new Dictionary<string, object> { ["seconds"] = _waitSeconds });
        }

        button.Disabled = !isAllowed;

        if (button.TooltipText == reason)
        {
            return;
        }

        button.TooltipText = reason;

        if (GetViewport().GuiGetHoveredControl() == button)
        {
            Callable.From(GetViewport().UpdateMouseCursorState).CallDeferred();
        }
    }

    private void AskToDeposit()
    {
        if (_vault is { } vault)
        {
            OpenQuestion(new GoldQuestion("vault.deposit-gold", () => vault.CanDeposit,
                () => vault.FindGoldDepositLimit(_playerGold), () => _playerGold,
                gold => EmitSignal(SignalName.DepositRequested, gold)));
        }
    }

    private void AskToWithdraw()
    {
        if (_vault is { } vault)
        {
            OpenQuestion(new GoldQuestion("vault.withdraw-gold", () => vault.CanWithdraw,
                () => vault.FindGoldWithdrawalLimit(_playerGold), () => vault.Gold ?? 0,
                gold => EmitSignal(SignalName.WithdrawalRequested, gold)));
        }
    }

    private void OpenQuestion(GoldQuestion question)
    {
        var limit = question.Limit();

        if (!question.IsAllowed() || limit == 0)
        {
            return;
        }

        _question = question;

        QuantityPopup.Open(_localizer.Text($"{question.KeyPrefix}.title"), BuildMessage(question),
            _localizer.Text($"{question.KeyPrefix}.confirm"), 0, limit, false);
    }

    private void RefreshQuestion()
    {
        if (_question is not { } question || !QuantityPopup.Visible)
        {
            return;
        }

        var limit = question.Limit();

        if (!question.IsAllowed() || limit == 0)
        {
            CloseQuestion();

            return;
        }

        QuantityPopup.ChangeMaximum(BuildMessage(question), limit);
    }

    private string BuildMessage(GoldQuestion question)
    {
        return _localizer.Text($"{question.KeyPrefix}.message", new Dictionary<string, object>
        {
            ["gold"] = question.AvailableGold().ToString("N0", CultureInfo.InvariantCulture),
        });
    }

    private void CloseQuestion()
    {
        QuantityPopup.Hide();
        _question = null;
    }

    private void CloseQuestionOnHide()
    {
        if (!IsVisibleInTree())
        {
            CloseQuestion();
        }
    }

    private record GoldQuestion(string KeyPrefix, Func<bool> IsAllowed, Func<int> Limit,
        Func<long> AvailableGold, Action<int> GoldRequest);
}
