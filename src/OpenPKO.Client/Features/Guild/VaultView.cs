using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Guild;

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
