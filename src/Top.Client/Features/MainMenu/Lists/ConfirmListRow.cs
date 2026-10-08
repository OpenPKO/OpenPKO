using Godot;
using Top.Client.UI;

namespace Top.Client.Features.MainMenu.Lists;

public partial class ConfirmListRow : VBoxContainer
{
    [Signal]
    public delegate void SelectedEventHandler();

    [Signal]
    public delegate void ActivatedEventHandler();

    [Signal]
    public delegate void ConfirmedEventHandler();

    [Export] public ListRow Row { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public InlineConfirmation InlineConfirmation { get; set; } = null!;

    [Export] public string ConfirmText { get; set; } = "Confirm";

    public bool IsConfirming => InlineConfirmation.IsOpen;

    public bool WasConfirmOpenedWithKeyboard => InlineConfirmation.WasOpenedWithKeyboard;

    public override void _Ready()
    {
        InlineConfirmation.ConfirmButton.Text = ConfirmText;

        Row.Toggled += EmitSelected;
        Row.Activated += () => EmitSignal(SignalName.Activated);
        InlineConfirmation.Confirmed += HideConfirmAndEmitConfirmed;
        InlineConfirmation.Cancelled += HideConfirmAndFocusRow;
    }

    public void Select()
    {
        Row.ButtonPressed = true;
    }

    public void Cancel()
    {
        InlineConfirmation.Cancel();
    }

    public void CloseConfirm()
    {
        InlineConfirmation.Close();
        InlineConfirmation.Hide();
    }

    protected void Ask(string question)
    {
        Select();

        InlineConfirmation.Show();
        InlineConfirmation.Ask(question);
    }

    private void HideConfirmAndEmitConfirmed()
    {
        InlineConfirmation.Hide();

        EmitSignal(SignalName.Confirmed);
    }

    private void HideConfirmAndFocusRow()
    {
        InlineConfirmation.Hide();

        if (WasConfirmOpenedWithKeyboard)
        {
            Row.GrabFocus();
        }
    }

    private void EmitSelected(bool isSelected)
    {
        if (isSelected)
        {
            EmitSignal(SignalName.Selected);
        }
    }
}
