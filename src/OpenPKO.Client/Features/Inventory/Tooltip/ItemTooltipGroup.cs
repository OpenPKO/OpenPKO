using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Inventory.Tooltip;

public partial class ItemTooltipGroup : HBoxContainer
{
    private const float CellGap = 8f;

    private const float LowerScreenShare = 0.55f;

    private const string PointerOffsetSetting = "display/mouse_cursor/tooltip_position_offset";

    private readonly List<ItemTooltip> _equippedTooltips = [];

    private Rect2 _cell;

    private Vector2 _pointerOffset;

    private Localizer _localizer = null!;

    [Export] public ItemTooltip HoveredTooltip { get; set; } = null!;

    [Export] public Container EquippedTooltips { get; set; } = null!;

    [Export] public PackedScene ItemTooltipScene { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;

        HoveredTooltip.Setup(localizer);
    }

    public override void _Ready()
    {
        _pointerOffset = ProjectSettings.GetSetting(PointerOffsetSetting).AsVector2();
        MinimumSizeChanged += PlaceBesideCell;
    }

    public void ShowItem(ItemDescription description,
        IReadOnlyList<EquippedItemDescription> equippedItems, Rect2 cell)
    {
        HoveredTooltip.ShowItem(description);
        ShowEquippedItems(equippedItems);
        Place(cell);
    }

    public void ShowItemAtPointer(ItemDescription description, Vector2 pointer)
    {
        HoveredTooltip.ShowItem(description);
        ShowEquippedItems([]);
        Show();
        MoveTo(pointer);
    }

    public void MoveTo(Vector2 pointer)
    {
        _cell = new Rect2(pointer, _pointerOffset);

        PlaceBesideCell();
    }

    public void ShowBlockedSlot(Rect2 cell)
    {
        HoveredTooltip.ShowBlockedSlot();
        ShowEquippedItems([]);
        Place(cell);
    }

    private void ShowEquippedItems(IReadOnlyList<EquippedItemDescription> equippedItems)
    {
        while (_equippedTooltips.Count < equippedItems.Count)
        {
            var tooltip = ItemTooltipScene.Instantiate<ItemTooltip>();

            tooltip.Setup(_localizer);

            EquippedTooltips.AddChild(tooltip);
            _equippedTooltips.Add(tooltip);
        }

        for (var index = 0; index < _equippedTooltips.Count; index++)
        {
            if (index < equippedItems.Count)
            {
                _equippedTooltips[index].ShowEquippedItem(equippedItems[index].Description,
                    equippedItems[index].SlotName);
            }
            else
            {
                _equippedTooltips[index].Hide();
            }
        }

        EquippedTooltips.Visible = equippedItems.Count > 0;
    }

    private void Place(Rect2 cell)
    {
        _cell = cell;

        Show();
        PlaceBesideCell();
    }

    private void PlaceBesideCell()
    {
        ResetSize();

        var size = Size;
        var screen = GetViewportRect().Size;
        var isRightOfCell = _cell.End.X + CellGap + size.X <= screen.X;
        var isBottomAligned = _cell.Position.Y > screen.Y * LowerScreenShare;
        var alignment = isBottomAligned ? SizeFlags.ShrinkEnd : SizeFlags.ShrinkBegin;

        MoveChild(HoveredTooltip, isRightOfCell ? 0 : -1);
        HoveredTooltip.SizeFlagsVertical = alignment;
        EquippedTooltips.SizeFlagsVertical = alignment;

        var x = isRightOfCell ? _cell.End.X + CellGap : _cell.Position.X - CellGap - size.X;
        var y = isBottomAligned ? _cell.End.Y - size.Y : _cell.Position.Y;

        GlobalPosition = new Vector2(Mathf.Max(x, 0f), Mathf.Clamp(y, 0f, Mathf.Max(screen.Y - size.Y, 0f)));
    }
}
