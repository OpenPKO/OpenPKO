using Godot;

namespace OpenPKO.Client.Features.Ships;

public partial class ShipBuildPartRow : PanelContainer
{
    [Signal] public delegate void StepRequestedEventHandler(int direction);

    [Export] public Label KeyLabel { get; set; } = null!;

    [Export] public Button PreviousButton { get; set; } = null!;

    [Export] public Label ValueLabel { get; set; } = null!;

    [Export] public Button NextButton { get; set; } = null!;

    public override void _Ready()
    {
        PreviousButton.Pressed += () => EmitSignal(SignalName.StepRequested, -1);
        NextButton.Pressed += () => EmitSignal(SignalName.StepRequested, 1);
    }

    public void SetPart(string name, bool canChange, bool isChanged)
    {
        ValueLabel.Text = name;
        PreviousButton.Disabled = !canChange;
        NextButton.Disabled = !canChange;
        ThemeTypeVariation = isChanged ? ShipBuildStyle.ToggledPartRow : ShipBuildStyle.PartRow;
    }
}
