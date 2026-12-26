using System.Globalization;
using Godot;

namespace OpenPKO.Client.Features.Guild;

public partial class VaultLogPager : HBoxContainer
{
    [Signal]
    public delegate void PreviousRequestedEventHandler();

    [Signal]
    public delegate void NextRequestedEventHandler();

    [Export] public Label PageLabel { get; set; } = null!;

    [Export] public Button PreviousButton { get; set; } = null!;

    [Export] public Button NextButton { get; set; } = null!;

    public override void _Ready()
    {
        PreviousButton.Pressed += () => EmitSignal(SignalName.PreviousRequested);
        NextButton.Pressed += () => EmitSignal(SignalName.NextRequested);
    }

    public void ShowLog(VaultLog log)
    {
        PageLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{log.Page} / {log.PageCount}");
        PreviousButton.Disabled = !log.CanGoToPreviousPage;
        NextButton.Disabled = !log.CanGoToNextPage;
    }
}
