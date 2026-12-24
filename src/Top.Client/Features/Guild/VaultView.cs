using Godot;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Features.Storage;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Textures;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Guild;

public partial class VaultView : CenterContainer
{
    private Vault? _vault;

    [Export] public StorageGrid StorageGrid { get; set; } = null!;

    public override void _Process(double delta)
    {
        if (IsVisibleInTree())
        {
            ShowWait();
        }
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

    public void ShowVault(Vault vault, CharacterInventory inventory)
    {
        _vault = vault;

        StorageGrid.ShowStorage(vault.Storage, inventory, vault);
        ShowWait();
    }

    private void ShowWait()
    {
        if (_vault != null)
        {
            StorageGrid.ShowWait(_vault.WaitLeft, Vault.WaitLength);
        }
    }
}
