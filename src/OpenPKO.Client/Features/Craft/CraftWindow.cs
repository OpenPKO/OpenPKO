using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Craft;

public partial class CraftWindow : WindowFrame
{
    private const int ProductSlot = -1;

    private const int SlotCellHeight = 44;

    private const int ProductCaptionWidth = 300;

    private const int MaterialCaptionLineCount = 2;

    private const string FairyGlyphPath = "res://Features/Inventory/Assets/SlotGlyphs/Fairy.png";

    private const string EquipmentGlyphPath = "res://Features/Inventory/Assets/SlotGlyphs/Body.png";

    private static readonly IReadOnlyDictionary<CraftSlotKind, string> SlotTextKeys =
        new Dictionary<CraftSlotKind, string>
        {
            [CraftSlotKind.Fairy] = "fairy",
            [CraftSlotKind.Blueprint] = "blueprint",
            [CraftSlotKind.Tool] = "tool",
            [CraftSlotKind.Material] = "material",
            [CraftSlotKind.Equipment] = "equipment",
            [CraftSlotKind.Catalyst] = "catalyst",
        };

    private static readonly IReadOnlySet<CraftSlotKind> MaterialRowSlotKinds = new HashSet<CraftSlotKind>
    {
        CraftSlotKind.Material, CraftSlotKind.Equipment, CraftSlotKind.Catalyst,
    };

    private readonly List<CraftSlot> _slots = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private CraftSession? _session;

    private CharacterInventory? _inventory;

    private CharacterState? _player;

    private CraftSkill? _shownSkill;

    private int? _hoveredSlot;

    private int? _draggedSlot;

    private int? _rejectedDropSlot;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void SlotDroppedEventHandler(int slot, int bagSlot);

    [Signal]
    public delegate void SlotTakeRequestedEventHandler(int slot);

    [Signal]
    public delegate void SlotRejectedEventHandler(string text);

    [Signal]
    public delegate void StartRequestedEventHandler();

    [Signal]
    public delegate void StopRequestedEventHandler();

    [Signal]
    public delegate void BetRequestedEventHandler(bool isBig);

    [Signal]
    public delegate void RunAddedEventHandler();

    [Signal]
    public delegate void RunRemovedEventHandler();

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Container SetupRow { get; set; } = null!;

    [Export] public Container MaterialRow { get; set; } = null!;

    [Export] public Control ProductArrow { get; set; } = null!;

    [Export] public CraftSlot Product { get; set; } = null!;

    [Export] public CraftGamePanel GamePanel { get; set; } = null!;

    [Export] public Control RepeatRow { get; set; } = null!;

    [Export] public PanelContainer RepeatCountBox { get; set; } = null!;

    [Export] public Label RepeatCountText { get; set; } = null!;

    [Export] public Button FewerRunsButton { get; set; } = null!;

    [Export] public Button MoreRunsButton { get; set; } = null!;

    [Export] public Button StopButton { get; set; } = null!;

    [Export] public Button BigButton { get; set; } = null!;

    [Export] public Button SmallButton { get; set; } = null!;

    [Export] public Button StartButton { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public PackedScene SlotScene { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        StartButton.Pressed += () => EmitSignal(SignalName.StartRequested);
        StopButton.Pressed += () => EmitSignal(SignalName.StopRequested);
        BigButton.Pressed += () => EmitSignal(SignalName.BetRequested, true);
        SmallButton.Pressed += () => EmitSignal(SignalName.BetRequested, false);
        FewerRunsButton.Pressed += () => EmitSignal(SignalName.RunRemoved);
        MoreRunsButton.Pressed += () => EmitSignal(SignalName.RunAdded);
        Product.Caption.CustomMinimumSize = new Vector2(ProductCaptionWidth, 0);
        Product.Cell.MouseEntered += () => HoverSlot(ProductSlot);
        Product.Cell.MouseExited += () => LeaveSlot(ProductSlot);
        VisibilityChanged += OnVisibilityChanged;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
        {
            EndDrag();
        }

        if (what is (int)NotificationDragBegin or (int)NotificationDragEnd)
        {
            ShowTooltip();
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible || _session is not { IsOpen: true } session)
        {
            return;
        }

        MarkDragTargets(session);
        GamePanel.Animate(delta, session);
    }

    public void Setup(ItemTable itemTable, ItemTooltipMapper itemTooltipMapper, TextureCache textureCache,
        Localizer localizer)
    {
        _itemTable = itemTable;
        _itemTooltipMapper = itemTooltipMapper;
        _textureCache = textureCache;
        _localizer = localizer;

        Product.Setup(textureCache);
        GamePanel.Setup(localizer);
        Tooltip.Setup(localizer);
        _localizer.Bind(StartButton, Button.PropertyName.Text, "craft.action.start");
        _localizer.Bind(StopButton, Button.PropertyName.Text, "craft.action.stop");
        _localizer.Bind(BigButton, Button.PropertyName.Text, "craft.action.big");
        _localizer.Bind(SmallButton, Button.PropertyName.Text, "craft.action.small");
        localizer.LanguageChanged += Refresh;
        TreeExiting += () => localizer.LanguageChanged -= Refresh;
    }

    public void SetSession(CraftSession session, CharacterInventory inventory)
    {
        _session = session;
        _inventory = inventory;

        if (session is not { IsOpen: true, Definition: { } definition })
        {
            return;
        }

        if (_shownSkill != session.Skill)
        {
            BuildSlots(session.Skill, definition);
        }

        Refresh();
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        Refresh();
    }

    private void OnVisibilityChanged()
    {
        if (!Visible)
        {
            _hoveredSlot = null;
        }

        ShowTooltip();
    }

    private void BuildSlots(CraftSkill skill, CraftSkillDefinition definition)
    {
        foreach (var child in SetupRow.GetChildren().Concat(MaterialRow.GetChildren()))
        {
            child.GetParent().RemoveChild(child);
            child.QueueFree();
        }

        _slots.Clear();
        _shownSkill = skill;

        _localizer.Bind(TitleLabel, Label.PropertyName.Text, $"craft.title.{definition.TextKeyPart}");
        GamePanel.ShowSkill(definition);

        for (var index = 0; index < definition.SlotKinds.Count; index++)
        {
            var isInMaterialRow = MaterialRowSlotKinds.Contains(definition.SlotKinds[index]);
            var row = isInMaterialRow ? MaterialRow : SetupRow;

            if (isInMaterialRow && row.GetChildCount() > 0)
            {
                row.AddChild(new Label
                {
                    Text = "+",
                    ThemeTypeVariation = CraftWindowStyle.Plus,
                    CustomMinimumSize = new Vector2(0, SlotCellHeight),
                    VerticalAlignment = VerticalAlignment.Center,
                    SizeFlagsVertical = SizeFlags.ShrinkBegin,
                    MouseFilter = MouseFilterEnum.Ignore,
                });
            }

            AddSlot(row, index, definition.SlotKinds[index]);
        }

        ProductArrow.Visible = definition.HasProduct;
        Product.Visible = definition.HasProduct;
        RepeatRow.Visible = definition.HasRepeatCount;
        StopButton.Visible = definition.HasStop;
        BigButton.Visible = !definition.HasStop;
        SmallButton.Visible = !definition.HasStop;
    }

    private void AddSlot(Container row, int index, CraftSlotKind kind)
    {
        var slot = SlotScene.Instantiate<CraftSlot>();

        row.AddChild(slot);
        slot.Setup(_textureCache);

        if (kind == CraftSlotKind.Material)
        {
            slot.SetCaptionLineCount(MaterialCaptionLineCount);
        }

        slot.Cell.MouseEntered += () => HoverSlot(index);
        slot.Cell.MouseExited += () => LeaveSlot(index);
        slot.Cell.GuiInput += received => ClickSlot(index, received);
        slot.Cell.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => DragSlotItem(index)),
            Callable.From<Vector2, Variant, bool>((_, data) => CanDropOn(index, DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropOn(index, DragPayload.From(data))));
        _slots.Add(slot);
    }

    private void Refresh()
    {
        if (_session is not { IsOpen: true, Definition: { } definition } session || _inventory is not { } inventory
            || _slots.Count != session.Slots.Count)
        {
            return;
        }

        var slots = session.Slots;
        var blueprint = session.FindBlueprint(inventory);
        var isRunning = session.Stage == CraftStage.Running;

        for (var index = 0; index < _slots.Count; index++)
        {
            FillSlot(_slots[index], index, slots[index], definition, blueprint, session, inventory);
        }

        FillProduct(definition, blueprint, session, inventory);
        GamePanel.ShowSession(session);
        FillRepeatCount(session);

        Note = isRunning ? _localizer.Text("craft.note.running") : string.Empty;
        CloseButton.Visible = session.CanClose;
        StartButton.Disabled = !session.CanStart;
        StopButton.Disabled = !isRunning;
        BigButton.Disabled = !isRunning;
        SmallButton.Disabled = !isRunning;

        ShowTooltip();
    }

    private void FillSlot(CraftSlot slot, int index, CraftSlotState state, CraftSkillDefinition definition,
        Blueprint? blueprint, CraftSession session, CharacterInventory inventory)
    {
        var instance = state.Item is { } filled ? inventory.Bag[filled.BagSlot] : null;
        var item = instance != null && _itemTable.TryGetById(instance.ItemId, out var entry) ? entry : null;
        var material = session.MaterialOf(index, inventory);
        var isMaterial = state.Kind == CraftSlotKind.Material;

        slot.FillItem(item, 1, item != null ? ItemTooltipMapper.RarityOf(item, instance!) : null,
            GlyphOf(state.Kind, definition, material));
        slot.Cell.SetBlocked(isMaterial && blueprint == null && item == null);
        slot.Cell.SetLocked(session.AreSlotsLocked);
        slot.FillCounter(session.CountMaterial(index, inventory), item != null);
        slot.Caption.Text = isMaterial && material != null && _itemTable.TryGetById(material.ItemId, out var named)
            ? named.Name
            : isMaterial
                ? _localizer.Text("craft.slot.material", new Dictionary<string, object>
                {
                    ["number"] = definition.SlotKinds.Take(index + 1).Count(kind => kind == CraftSlotKind.Material),
                })
                : _localizer.Text($"craft.slot.{SlotTextKeys[state.Kind]}");
        slot.MarkDrop(null, session.AreSlotsLocked);
    }

    private void FillProduct(CraftSkillDefinition definition, Blueprint? blueprint, CraftSession session,
        CharacterInventory inventory)
    {
        if (!definition.HasProduct)
        {
            return;
        }

        var madeInstance = session.Result?.ProductBagSlot is { } productSlot && productSlot < inventory.Bag.Count
            ? inventory.Bag[productSlot]
            : null;
        var made = madeInstance != null && _itemTable.TryGetById(madeInstance.ItemId, out var madeEntry)
            ? madeEntry
            : null;
        var named = blueprint?.ProductId is { } productId && _itemTable.TryGetById(productId, out var entry)
            ? entry
            : null;

        Product.FillItem(made, made != null ? madeInstance!.Count : 1, null, named?.IconPath);
        Product.Cell.SetBlocked(blueprint == null && made == null);
        Product.Caption.Text = (made ?? named)?.Name ?? string.Empty;
        Product.Caption.ThemeTypeVariation = made != null
            ? CraftWindowStyle.MadeProductName
            : CraftWindowStyle.ProductName;
    }

    private void FillRepeatCount(CraftSession session)
    {
        var isLocked = session.AreSlotsLocked;

        RepeatCountText.Text = session.RepeatCount.ToString(CultureInfo.InvariantCulture);
        RepeatCountText.ThemeTypeVariation = isLocked
            ? CraftWindowStyle.DisabledRepeatCountText
            : CraftWindowStyle.RepeatCountText;
        RepeatCountBox.ThemeTypeVariation = isLocked
            ? CraftWindowStyle.ReadOnlyRepeatCount
            : CraftWindowStyle.RepeatCount;
        FewerRunsButton.Disabled = isLocked || session.RepeatCount <= 1;
        MoreRunsButton.Disabled = isLocked;
    }

    private string? GlyphOf(CraftSlotKind kind, CraftSkillDefinition definition, BlueprintMaterial? material)
    {
        return kind switch
        {
            CraftSlotKind.Fairy => FairyGlyphPath,
            CraftSlotKind.Blueprint => IconPathOf(definition.BlueprintItemId),
            CraftSlotKind.Tool => IconPathOf(definition.ToolItemId),
            CraftSlotKind.Material => IconPathOf(material?.ItemId),
            CraftSlotKind.Equipment => EquipmentGlyphPath,
            CraftSlotKind.Catalyst => IconPathOf(CraftSession.FirstCatalystId),
            _ => null,
        };
    }

    private string? IconPathOf(int? itemId)
    {
        return itemId is { } id && _itemTable.TryGetById(id, out var item) ? item.IconPath : null;
    }

    private ItemEntry? FindDraggedItem(DragPayload? payload)
    {
        if (payload is not { Source: DragSource.Bag or DragSource.Craft } || _inventory is not { } inventory
                                                                         || payload.Slot < 0
                                                                         || payload.Slot >= inventory.Bag.Count)
        {
            return null;
        }

        return inventory.Bag[payload.Slot] is { } instance && _itemTable.TryGetById(instance.ItemId, out var item)
            ? item
            : null;
    }

    private CraftSlotCheck? CheckDrop(int index, DragPayload? payload)
    {
        return _session is { } session && _inventory is { } inventory && FindDraggedItem(payload) is { } item
            ? session.Check(index, item, inventory)
            : null;
    }

    private void MarkDragTargets(CraftSession session)
    {
        var viewport = GetViewport();
        var payload = viewport.GuiIsDragging() ? DragPayload.From(viewport.GuiGetDragData()) : null;
        var hovered = viewport.GuiGetHoveredControl();

        _rejectedDropSlot = null;

        for (var index = 0; index < _slots.Count; index++)
        {
            var check = payload != null && !session.AreSlotsLocked ? CheckDrop(index, payload) : null;

            _slots[index].MarkDrop(check, session.AreSlotsLocked);

            if (check == CraftSlotCheck.NeedsBlueprint && hovered == _slots[index].Cell)
            {
                _rejectedDropSlot = index;
            }
        }
    }

    private Variant DragSlotItem(int index)
    {
        if (_session is not { IsOpen: true, AreSlotsLocked: false } session
            || session.Slots[index].Item is not { } item)
        {
            return default;
        }

        var cell = _slots[index].Cell;

        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedSlot = index;

        return new DragPayload { Source = DragSource.Craft, Slot = item.BagSlot, ItemId = item.ItemId };
    }

    private bool CanDropOn(int index, DragPayload? payload)
    {
        return CheckDrop(index, payload) == CraftSlotCheck.Accepts;
    }

    private void DropOn(int index, DragPayload? payload)
    {
        if (payload != null && CanDropOn(index, payload))
        {
            EmitSignal(SignalName.SlotDropped, index, payload.Slot);
        }
    }

    private void EndDrag()
    {
        var isDropped = GetViewport().GuiIsDragSuccessful();

        if (_draggedSlot is { } dragged && dragged < _slots.Count)
        {
            _slots[dragged].Cell.SetDragged(false);

            if (!isDropped)
            {
                EmitSignal(SignalName.SlotTakeRequested, dragged);
            }
        }

        if (!isDropped && _rejectedDropSlot != null)
        {
            EmitSignal(SignalName.SlotRejected, _localizer.Text("craft.slot-rejection.blueprint-first"));
        }

        _draggedSlot = null;
        _rejectedDropSlot = null;

        foreach (var slot in _slots)
        {
            slot.MarkDrop(null, _session?.AreSlotsLocked ?? false);
        }
    }

    private void ClickSlot(int index, InputEvent received)
    {
        if (received is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
        {
            return;
        }

        _slots[index].Cell.AcceptEvent();

        if (_session is { IsOpen: true, AreSlotsLocked: false } session && session.Slots[index].Item != null)
        {
            EmitSignal(SignalName.SlotTakeRequested, index);
        }
    }

    private void HoverSlot(int index)
    {
        _hoveredSlot = index;

        ShowTooltip();
    }

    private void LeaveSlot(int index)
    {
        if (_hoveredSlot != index)
        {
            return;
        }

        _hoveredSlot = null;

        ShowTooltip();
    }

    private void ShowTooltip()
    {
        if (_hoveredSlot is not { } index || !IsVisibleInTree() || _player == null || _inventory == null
            || GetViewport().GuiIsDragging() || _session is not { IsOpen: true } session
            || BagSlotAt(index, session) is not { } bagSlot || bagSlot >= _inventory.Bag.Count
            || _inventory.Bag[bagSlot] is not { } instance
            || !_itemTable.TryGetById(instance.ItemId, out var item))
        {
            Tooltip.Hide();

            return;
        }

        var cell = index == ProductSlot ? Product.Cell : _slots[index].Cell;

        Tooltip.ShowItem(_itemTooltipMapper.Map(item, instance, ItemPlace.Bag, _player, DateTimeOffset.UtcNow), [],
            cell.GetGlobalRect());
    }

    private int? BagSlotAt(int index, CraftSession session)
    {
        return index == ProductSlot ? session.Result?.ProductBagSlot
            : index < session.Slots.Count && index < _slots.Count ? session.Slots[index].Item?.BagSlot
            : null;
    }
}
