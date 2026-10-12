using System.Collections.Generic;
using Godot;
using Top.Client.Features.Lobby.Select.Widgets;
using Top.Client.Messages.Account.Data;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Inventory.Bag;

public partial class BagUnlockForm : PanelContainer
{
    private static readonly LocalizedText WrongCodeError = new("inventory.unlock-form.wrong-code");

    private static readonly LocalizedText LengthError = new("inventory.unlock-form.length-error",
        new Dictionary<string, object>
        {
            ["shortest"] = SecurityCode.ShortestLength, ["longest"] = SecurityCode.LongestLength,
        });

    private Localizer _localizer = null!;

    [Signal]
    public delegate void UnlockRequestedEventHandler(string code);

    [Signal]
    public delegate void CodeRejectedEventHandler(string error);

    [Export] public SecurityCodeEdit CodeEdit { get; set; } = null!;

    [Export] public Button UnlockButton { get; set; } = null!;

    public bool IsWaiting { get; private set; }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public override void _Ready()
    {
        CodeEdit.TextChanged += _ => UpdateUnlockButton();
        CodeEdit.TextSubmitted += _ => Unlock();

        UnlockButton.Pressed += Unlock;
    }

    public void Clear()
    {
        CodeEdit.Text = string.Empty;

        UpdateUnlockButton();
    }

    public void FocusCode()
    {
        if (IsVisibleInTree() && !IsWaiting)
        {
            CodeEdit.Edit();
        }
    }

    public void ShowWaiting(bool isWaiting)
    {
        IsWaiting = isWaiting;

        CodeEdit.Editable = !isWaiting;

        UpdateUnlockButton();
    }

    public void RejectCode()
    {
        RejectCode(WrongCodeError);
    }

    private void RejectCode(LocalizedText error)
    {
        Clear();
        FocusCode();
        EmitSignal(SignalName.CodeRejected, _localizer.Text(error));
    }

    private void Unlock()
    {
        if (IsWaiting || CodeEdit.Text.Length == 0)
        {
            return;
        }

        if (!SecurityCode.IsValid(CodeEdit.Text))
        {
            RejectCode(LengthError);

            return;
        }

        EmitSignal(SignalName.UnlockRequested, CodeEdit.Text);
    }

    private void UpdateUnlockButton()
    {
        UnlockButton.Disabled = IsWaiting || CodeEdit.Text.Length == 0;
    }
}
