using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Lobby.Select.Widgets;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Lobby.Select.Forms;

public partial class SecurityCodeForm : VBoxContainer
{
    private static readonly LocalizedText LengthError = new("lobby.security-code-form.length-error",
        new Dictionary<string, object>
        {
            ["shortest"] = SecurityCode.ShortestLength, ["longest"] = SecurityCode.LongestLength,
        });

    private static readonly LocalizedText MismatchError = new("lobby.security-code-form.mismatch-error");

    private Localizer _localizer = null!;

    private LineEdit[] _fields = [];

    [Signal]
    public delegate void CreateRequestedEventHandler(string code);

    [Signal]
    public delegate void ChangeRequestedEventHandler(string currentCode, string newCode);

    [Signal]
    public delegate void LeaveRequestedEventHandler();

    [Export] public bool AsksCurrentCode { get; set; }

    [Export] public Control CurrentCodeField { get; set; } = null!;

    [Export] public SecurityCodeEdit CurrentCodeEdit { get; set; } = null!;

    [Export] public SecurityCodeEdit NewCodeEdit { get; set; } = null!;

    [Export] public SecurityCodeEdit RepeatCodeEdit { get; set; } = null!;

    [Export] public Label ErrorLabel { get; set; } = null!;

    [Export] public Button LeaveButton { get; set; } = null!;

    [Export] public Button SaveButton { get; set; } = null!;

    public bool IsWaiting { get; private set; }

    public Control FirstField => _fields[0];

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public override void _Ready()
    {
        CurrentCodeField.Visible = AsksCurrentCode;

        _fields = AsksCurrentCode
            ? [CurrentCodeEdit, NewCodeEdit, RepeatCodeEdit]
            : [NewCodeEdit, RepeatCodeEdit];

        foreach (var edit in _fields)
        {
            edit.TextChanged += _ => ShowChange();
        }

        for (var index = 0; index < _fields.Length - 1; index++)
        {
            var next = _fields[index + 1];

            _fields[index].TextSubmitted += _ => next.Edit();
        }

        _fields[^1].TextSubmitted += _ => Save();

        SaveButton.Pressed += Save;
        LeaveButton.Pressed += () => EmitSignal(SignalName.LeaveRequested);

        LinkFocus();
    }

    public void Open()
    {
        foreach (var edit in _fields)
        {
            edit.Text = string.Empty;
        }

        HideError();
        SetWaiting(false);

        _fields[0].Edit();
    }

    public void SetWaiting(bool isWaiting)
    {
        IsWaiting = isWaiting;

        foreach (var edit in _fields)
        {
            edit.Editable = !isWaiting;
        }

        LeaveButton.Disabled = isWaiting;

        UpdateSaveButton();

        if (!isWaiting && GetViewport().GuiGetFocusOwner() is LineEdit focused && _fields.Contains(focused))
        {
            focused.Edit();
        }
    }

    public void ShowError(LocalizedText text)
    {
        _localizer.Bind(ErrorLabel, Label.PropertyName.Text, text);
        ErrorLabel.Visible = true;
    }

    public void RejectCurrentCode(LocalizedText error)
    {
        CurrentCodeEdit.Text = string.Empty;

        ShowError(error);
        UpdateSaveButton();

        CurrentCodeEdit.Edit();
    }

    public void LinkAbove(Control upper)
    {
        foreach (var field in _fields)
        {
            field.FocusNeighborTop = field.GetPathTo(upper);
        }
    }

    private bool IsFilled()
    {
        return _fields.All(edit => edit.Text.Length > 0);
    }

    private void Save()
    {
        if (IsWaiting || !IsFilled())
        {
            return;
        }

        var code = NewCodeEdit.Text;

        if (!SecurityCode.IsValid(code))
        {
            RejectCodes(LengthError);
        }
        else if (RepeatCodeEdit.Text != code)
        {
            RejectCodes(MismatchError);
        }
        else if (AsksCurrentCode)
        {
            EmitSignal(SignalName.ChangeRequested, CurrentCodeEdit.Text, code);
        }
        else
        {
            EmitSignal(SignalName.CreateRequested, code);
        }
    }

    private void RejectCodes(LocalizedText error)
    {
        NewCodeEdit.Text = string.Empty;
        RepeatCodeEdit.Text = string.Empty;

        ShowError(error);
        UpdateSaveButton();

        NewCodeEdit.Edit();
    }

    private void ShowChange()
    {
        HideError();
        UpdateSaveButton();
    }

    private void HideError()
    {
        ErrorLabel.Visible = false;
    }

    private void UpdateSaveButton()
    {
        SaveButton.Disabled = IsWaiting || !IsFilled();
    }

    private void LinkFocus()
    {
        for (var index = 0; index < _fields.Length - 1; index++)
        {
            LinkSideBySide(_fields[index], _fields[index + 1]);
        }

        LinkSideBySide(LeaveButton, SaveButton);

        foreach (var edit in _fields[..^1])
        {
            edit.FocusNeighborBottom = edit.GetPathTo(LeaveButton);
        }

        LeaveButton.FocusNeighborTop = LeaveButton.GetPathTo(_fields[0]);
        LinkOver(_fields[^1], SaveButton);

        _fields[^1].FocusNext = _fields[^1].GetPathTo(LeaveButton);
        LeaveButton.FocusPrevious = LeaveButton.GetPathTo(_fields[^1]);
    }

    private static void LinkSideBySide(Control left, Control right)
    {
        left.FocusNeighborRight = left.GetPathTo(right);
        right.FocusNeighborLeft = right.GetPathTo(left);
        left.FocusNext = left.GetPathTo(right);
        right.FocusPrevious = right.GetPathTo(left);
    }

    private static void LinkOver(Control upper, Control lower)
    {
        upper.FocusNeighborBottom = upper.GetPathTo(lower);
        lower.FocusNeighborTop = lower.GetPathTo(upper);
    }
}
