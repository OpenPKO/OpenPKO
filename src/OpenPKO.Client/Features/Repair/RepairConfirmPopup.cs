using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Repair;

public partial class RepairConfirmPopup : ConfirmPopup
{
    private Localizer _localizer = null!;

    [Export] public Label PriceAmount { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void Open(string itemName, int gold)
    {
        PriceAmount.Text = gold.ToString("N0", CultureInfo.InvariantCulture);

        Open(_localizer.Text("repair.confirm.title"),
            _localizer.Text("repair.confirm.question", new Dictionary<string, object> { ["name"] = itemName }),
            _localizer.Text("repair.confirm.confirm"), false);
    }
}
