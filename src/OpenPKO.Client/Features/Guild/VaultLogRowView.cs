using System.Globalization;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Guild;

public partial class VaultLogRowView : MarginContainer
{
    [Export] public Label TimeLabel { get; set; } = null!;

    [Export] public Label MemberLabel { get; set; } = null!;

    [Export] public Label ActionLabel { get; set; } = null!;

    [Export] public Label ItemLabel { get; set; } = null!;

    [Export] public Control Gold { get; set; } = null!;

    [Export] public Label GoldLabel { get; set; } = null!;

    public void FillRow(VaultLogRow row, string? itemName, Localizer localizer)
    {
        TimeLabel.Text = row.Time;
        MemberLabel.Text = row.MemberName ?? localizer.Text("vault.log.former-member");
        MemberLabel.ThemeTypeVariation = row.MemberName != null ? VaultLogStyle.Member : VaultLogStyle.FormerMember;
        ActionLabel.Text = localizer.Text(row.IsDeposit ? "vault.log.deposit" : "vault.log.withdrawal");
        ActionLabel.ThemeTypeVariation = row.IsDeposit ? VaultLogStyle.Action : VaultLogStyle.WarningAction;
        ItemLabel.Visible = itemName != null;
        ItemLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{row.Amount} {itemName}");
        Gold.Visible = itemName == null;
        GoldLabel.Text = row.Amount.ToString("N0", CultureInfo.InvariantCulture);
    }
}
