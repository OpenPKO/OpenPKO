using System;
using System.Collections.Generic;
using Godot;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Bag;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Messages.NpcShop.Data;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Textures;
using Top.Client.UI;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.NpcShop;

public partial class NpcShopWindow : WindowFrame
{
    private const int SlotCount = 40;

    private const int ColumnCount = 4;

    private const int TitleRowSeparation = 24;

    private const int HeadingSeparation = 8;

    private static readonly IReadOnlyDictionary<NpcShopPageKind, string> PageKeys =
        new Dictionary<NpcShopPageKind, string>
        {
            [NpcShopPageKind.Weapons] = "npc-shop.page.weapons",
            [NpcShopPageKind.Armor] = "npc-shop.page.armor",
            [NpcShopPageKind.Other] = "npc-shop.page.other",
        };

    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    private readonly List<ItemCell> _cells = [];

    private readonly List<Button> _tabs = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private NpcShopSession? _shop;

    private CharacterInventory? _inventory;

    private CharacterState? _player;

    private ItemCell? _hoveredCell;

    private ItemCell? _draggedCell;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void PageSelectedEventHandler(int index);

    [Signal]
    public delegate void ShopItemClickedEventHandler(int index, Rect2 cell);

    [Signal]
    public delegate void ShopItemQuickBuyRequestedEventHandler(int index);

    [Signal]
    public delegate void BagItemDroppedEventHandler(int bagSlot, Rect2 anchor);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Control TitleRow { get; set; } = null!;

    [Export] public Control TabRow { get; set; } = null!;

    [Export] public Container Tabs { get; set; } = null!;

    [Export] public ScrollContainer ShopItems { get; set; } = null!;

    [Export] public GridContainer ShopItemGrid { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public Control DropRing { get; set; } = null!;

    [Export] public PackedScene ItemCellScene { get; set; } = null!;

    [Export] public ButtonGroup PageButtonGroup { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        VisibilityChanged += ShowTooltip;

        foreach (var area in new Control[] { ShopItems, TabRow, TitleBar })
        {
            area.SetDragForwarding(
                Callable.From<Vector2, Variant>(_ => default),
                Callable.From<Vector2, Variant, bool>((_, data) => IsBagItem(DragPayload.From(data))),
                Callable.From<Vector2, Variant>((_, data) => DropBagItem(DragPayload.From(data), null)));
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
        {
            _draggedCell?.SetDragged(false);
            _draggedCell = null;
            DropRing.Hide();
        }

        if (what is (int)NotificationDragBegin or (int)NotificationDragEnd)
        {
            ShowTooltip();
        }
    }

    public override void _Process(double delta)
    {
        var viewport = GetViewport();
        var hovered = viewport.GuiGetHoveredControl();

        DropRing.Visible = Visible && viewport.GuiIsDragging()
                           && IsBagItem(DragPayload.From(viewport.GuiGetDragData()))
                           && hovered != null && (hovered == this || IsAncestorOf(hovered));

        if (DropRing.Visible)
        {
            DropRing.GlobalPosition = GlobalPosition;
            DropRing.Size = Size;
        }
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        return IsBagItem(DragPayload.From(data));
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        DropBagItem(DragPayload.From(data), null);
    }

    public void Setup(ItemTable itemTable, ItemTooltipMapper itemTooltipMapper, TextureCache textureCache,
        Localizer localizer)
    {
        _itemTable = itemTable;
        _itemTooltipMapper = itemTooltipMapper;
        _textureCache = textureCache;
        _localizer = localizer;

        Tooltip.Setup(localizer);
        localizer.LanguageChanged += ShowTooltip;
        TreeExiting += () => localizer.LanguageChanged -= ShowTooltip;
    }

    public void ShowShop(NpcShopSession shop, CharacterInventory? inventory)
    {
        _shop = shop;
        _inventory = inventory;

        Title = shop.NpcName;
        Note = shop.NpcRole;

        ShowTabs(shop);
        ShowShopItems();
        ShowTooltip();
        Callable.From(FitNote).CallDeferred();
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        ShowTooltip();
    }

    public void ScrollToTop()
    {
        ShopItems.ScrollVertical = 0;
    }

    private static bool IsBagItem(DragPayload? payload)
    {
        return payload is { Source: DragSource.Bag };
    }

    private void FitNote()
    {
        if (_shop == null || _shop.NpcRole.Length == 0)
        {
            return;
        }

        var room = TitleRow.Size.X - CloseButton.Size.X - TitleRowSeparation;
        var needed = TextWidthOf(TitleLabel, _shop.NpcName) + HeadingSeparation
                     + TextWidthOf(NoteLabel, _shop.NpcRole.ToUpperInvariant());

        Note = needed <= room ? _shop.NpcRole : string.Empty;
    }

    private static float TextWidthOf(Label label, string text)
    {
        return label.GetThemeFont(FontName).GetStringSize(text, fontSize: label.GetThemeFontSize(FontSizeName)).X;
    }

    private void ShowTabs(NpcShopSession shop)
    {
        while (_tabs.Count < shop.Pages.Count)
        {
            var index = _tabs.Count;
            var tab = new Button
            {
                ThemeTypeVariation = InventoryWindowStyle.Tab,
                ToggleMode = true,
                ButtonGroup = PageButtonGroup,
                FocusMode = FocusModeEnum.None,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            };

            tab.Pressed += () => EmitSignal(SignalName.PageSelected, index);
            Tabs.AddChild(tab);
            _tabs.Add(tab);
        }

        for (var index = 0; index < _tabs.Count; index++)
        {
            var isShown = index < shop.Pages.Count;

            _tabs[index].Visible = isShown;

            if (isShown)
            {
                _localizer.Bind(_tabs[index], Button.PropertyName.Text, PageKeys[shop.Pages[index].Kind]);
                _tabs[index].SetPressedNoSignal(index == shop.SelectedPageIndex);
            }
        }

        TabRow.Visible = shop.Pages.Count > 1;
    }

    private void ShowShopItems()
    {
        var shopItems = _shop?.SelectedPage?.ItemIds ?? [];
        var slotCount = Math.Max(SlotCount, (shopItems.Count + ColumnCount - 1) / ColumnCount * ColumnCount);

        while (_cells.Count < slotCount)
        {
            AddCell();
        }

        for (var index = 0; index < _cells.Count; index++)
        {
            var cell = _cells[index];

            cell.Visible = index < slotCount;

            if (FindShopItem(index) is { } item)
            {
                cell.ShowItem(item, _inventory?.CountInBag(item.Id) ?? 0, false);
                cell.SetMark(ItemTooltipMapper.RarityOf(item, ItemTooltipMapper.CreateBagItem(item, 1)),
                    _itemTooltipMapper.GemColorOf(item));
            }
            else
            {
                cell.ShowItem(null, 0, false);
                cell.SetMark(null, null);
            }
        }
    }

    private void AddCell()
    {
        var cell = ItemCellScene.Instantiate<ItemCell>();
        var index = _cells.Count;

        cell.Setup(_textureCache);
        cell.MouseEntered += () => HoverCell(cell);
        cell.MouseExited += () => LeaveCell(cell);
        cell.GuiInput += received => ClickCell(index, received);
        cell.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => DragShopItem(index)),
            Callable.From<Vector2, Variant, bool>((_, data) => IsBagItem(DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropBagItem(DragPayload.From(data), cell)));
        ShopItemGrid.AddChild(cell);
        _cells.Add(cell);
    }

    private ItemEntry? FindShopItem(int index)
    {
        return _shop?.ShopItemAt(index) is { } itemId && _itemTable.TryGetById(itemId, out var item) ? item : null;
    }

    private void ClickCell(int index, InputEvent received)
    {
        if (received is not InputEventMouseButton { Pressed: false } click || FindShopItem(index) == null)
        {
            return;
        }

        if (click.ButtonIndex == MouseButton.Left)
        {
            _cells[index].AcceptEvent();
            EmitSignal(SignalName.ShopItemClicked, index, _cells[index].GetGlobalRect());
        }
        else if (click.ButtonIndex == MouseButton.Right)
        {
            _cells[index].AcceptEvent();
            EmitSignal(SignalName.ShopItemQuickBuyRequested, index);
        }
    }

    private Variant DragShopItem(int index)
    {
        if (FindShopItem(index) is not { } item)
        {
            return default;
        }

        var cell = _cells[index];

        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedCell = cell;

        return new DragPayload { Source = DragSource.NpcShop, Slot = index, ItemId = item.Id };
    }

    private void DropBagItem(DragPayload? payload, ItemCell? cell)
    {
        if (!IsBagItem(payload))
        {
            return;
        }

        var anchor = cell?.GetGlobalRect() ?? new Rect2(GetGlobalMousePosition(), Vector2.Zero);

        EmitSignal(SignalName.BagItemDropped, payload!.Slot, anchor);
    }

    private void HoverCell(ItemCell cell)
    {
        _hoveredCell = cell;

        ShowTooltip();
    }

    private void LeaveCell(ItemCell cell)
    {
        if (_hoveredCell != cell)
        {
            return;
        }

        _hoveredCell = null;

        ShowTooltip();
    }

    private void ShowTooltip()
    {
        if (_hoveredCell == null || !IsVisibleInTree() || _player == null || GetViewport().GuiIsDragging()
            || FindShopItem(_cells.IndexOf(_hoveredCell)) is not { } item)
        {
            Tooltip.Hide();

            return;
        }

        var description = _itemTooltipMapper.Map(item, ItemTooltipMapper.CreateBagItem(item, 1), ItemPlace.NpcShop,
            _player, DateTimeOffset.UtcNow) with { Stack = null };

        Tooltip.ShowItem(description, [], _hoveredCell.GetGlobalRect());
    }
}
