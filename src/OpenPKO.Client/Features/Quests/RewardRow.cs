using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Quests;

public partial class RewardRow : PressablePanel
{
    private const float ItemRowHeight = 48f;

    private const float AmountRowHeight = 28f;

    [Export] public ItemCell Cell { get; set; } = null!;

    [Export] public TextureRect GoldIcon { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label AmountLabel { get; set; } = null!;

    public void Setup(TextureCache textureCache)
    {
        Cell.Setup(textureCache);
    }

    public void SetItem(ItemEntry? item, string name, string count, int? rarity, Color? gemColor)
    {
        Cell.Visible = true;
        Cell.ShowItem(item, 0, isDisabled: false);
        Cell.SetMark(rarity, gemColor);
        GoldIcon.Visible = false;
        NameLabel.Visible = true;
        NameLabel.Text = name;
        AmountLabel.Text = count;
        AmountLabel.ThemeTypeVariation = RewardRowStyle.Count;
        CustomMinimumSize = new Vector2(0f, ItemRowHeight);
    }

    public void SetAmount(string? name, string amount)
    {
        Cell.Visible = false;
        GoldIcon.Visible = name == null;
        NameLabel.Visible = name != null;
        NameLabel.Text = name ?? string.Empty;
        AmountLabel.Text = amount;
        AmountLabel.ThemeTypeVariation = RewardRowStyle.Amount;
        CustomMinimumSize = new Vector2(0f, AmountRowHeight);
    }

    public void SetSelection(bool isSelectable, bool isSelected)
    {
        ThemeTypeVariation = isSelectable ? RewardRowStyle.SelectableRow : RewardRowStyle.Row;
        FocusMode = isSelectable ? FocusModeEnum.All : FocusModeEnum.None;
        MouseDefaultCursorShape = isSelectable ? CursorShape.PointingHand : CursorShape.Arrow;
        SetPressedNoSignal(isSelected);
    }
}
