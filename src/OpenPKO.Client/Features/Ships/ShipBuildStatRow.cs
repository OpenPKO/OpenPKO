using Godot;

namespace OpenPKO.Client.Features.Ships;

public partial class ShipBuildStatRow : HBoxContainer
{
    [Export] public Label KeyLabel { get; set; } = null!;

    [Export] public ShipBuildStatBar Bar { get; set; } = null!;

    [Export] public Label ValueLabel { get; set; } = null!;

    [Export] public Label ChangeLabel { get; set; } = null!;

    public void SetStat(string value, float ratio, float previousRatio, string change, bool isLoss)
    {
        ValueLabel.Text = value;
        ChangeLabel.Text = change;
        ChangeLabel.ThemeTypeVariation = isLoss ? ShipBuildStyle.ErrorStatChange : ShipBuildStyle.StatChange;
        Bar.SetRatio(ratio, previousRatio);
    }
}
