using Godot;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Features.Storage;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Textures;
using Top.Client.UI;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Bank;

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
