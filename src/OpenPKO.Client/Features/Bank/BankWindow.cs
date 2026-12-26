using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Bank;

public partial class BankWindow : WindowFrame
{
    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public StorageGrid StorageGrid { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
    }

    public void Setup(ItemTable itemTable, ItemTooltipMapper itemTooltipMapper, TextureCache textureCache,
        Localizer localizer)
    {
        StorageGrid.Setup(itemTable, itemTooltipMapper, textureCache, localizer);
    }

    public void SetPlayer(CharacterState player)
    {
        StorageGrid.SetPlayer(player);
    }

    public void ShowBank(BankSession bank, CharacterInventory inventory)
    {
        StorageGrid.ShowStorage(bank.Storage, inventory, bank);
    }
}
