using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Blacksmith;

public partial class BlacksmithSlot : VBoxContainer
{
    [Export] public ItemCell Cell { get; set; } = null!;

    [Export] public Label Caption { get; set; } = null!;

    public void Setup(TextureCache textureCache)
    {
        Cell.Setup(textureCache);
    }

    public void ShowItem(ItemEntry? item, int? rarity, Color? gemColor)
    {
        Cell.ShowItem(item, 1, false);
        Cell.SetMark(item != null ? rarity : null, item != null ? gemColor : null);
    }

    public void ShowDrop(BlacksmithSlotDrop drop)
    {
        Cell.ShowDropRing(drop == BlacksmithSlotDrop.Accepts);
        Cell.SetFaded(drop == BlacksmithSlotDrop.Rejects);
        Caption.ThemeTypeVariation = drop switch
        {
            BlacksmithSlotDrop.Accepts => BlacksmithSlotStyle.PrimaryCaption,
            BlacksmithSlotDrop.Rejects => BlacksmithSlotStyle.DisabledCaption,
            _ => BlacksmithSlotStyle.Caption,
        };
    }

    public void SetLocked(bool isLocked)
    {
        Cell.SetLocked(isLocked);
    }
}
