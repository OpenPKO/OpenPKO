using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Blacksmith;

public partial class BlacksmithWindow : WindowFrame
{
    private const int RowHeight = 24;

    private const int RowLabelWidth = 88;

    private const int RowSeparation = Spacing.Space8;

    private const int SlotCellHeight = 44;

    private const string ChangeArrowIcon = "arrow_forward";

    private static readonly IReadOnlyDictionary<BlacksmithSlotKind, string> SlotTextKeys =
        new Dictionary<BlacksmithSlotKind, string>
        {
            [BlacksmithSlotKind.Equipment] = "equipment",
            [BlacksmithSlotKind.AttributeGem] = "attribute-gem",
            [BlacksmithSlotKind.RefiningGem] = "refining-gem",
            [BlacksmithSlotKind.Stabilizer] = "stabilizer",
            [BlacksmithSlotKind.Catalyst] = "catalyst",
            [BlacksmithSlotKind.CompositionScroll] = "composition-scroll",
            [BlacksmithSlotKind.Gem] = "gem",
            [BlacksmithSlotKind.StrengtheningScroll] = "strengthening-scroll",
            [BlacksmithSlotKind.StrengtheningCrystal] = "strengthening-crystal",
            [BlacksmithSlotKind.UpgradeStone] = "upgrade-stone",
            [BlacksmithSlotKind.Pliers] = "pliers",
        };

    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    private readonly List<BlacksmithSlot> _slots = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private BlacksmithPreviewMapper _previewMapper = null!;

    private BlacksmithSession? _session;

    private CharacterInventory? _inventory;

    private CharacterState? _player;

    private ForgeKind? _shownKind;

    private BlacksmithPreview _preview = BlacksmithPreview.None;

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
    public delegate void ActionRequestedEventHandler();

    [Signal]
    public delegate void CombineConfirmedEventHandler();

    [Signal]
    public delegate void CombineCancelledEventHandler();

    [Signal]
    public delegate void CostAnsweredEventHandler(bool isAccepted);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Container SlotRow { get; set; } = null!;

    [Export] public Label MainItemName { get; set; } = null!;

    [Export] public Container PreviewRows { get; set; } = null!;

    [Export] public Control ActionBlockArea { get; set; } = null!;

    [Export] public Label ActionBlockText { get; set; } = null!;

    [Export] public Control Hint { get; set; } = null!;

    [Export] public Label HintText { get; set; } = null!;

    [Export] public Control Progress { get; set; } = null!;

    [Export] public Label ProgressTime { get; set; } = null!;

    [Export] public ProgressBar ProgressLine { get; set; } = null!;

    [Export] public Button ActionButton { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public BlacksmithConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public PackedScene SlotScene { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        ActionButton.Pressed += () => EmitSignal(SignalName.ActionRequested);
        ConfirmPopup.Confirmed += () => AnswerConfirm(true);
        ConfirmPopup.Closed += () => AnswerConfirm(false);
        ConfirmPopup.CancelKeyPressed += () => EmitSignal(SignalName.CloseRequested);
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

        if (session.Stage == BlacksmithStage.Forging)
        {
            UpdateProgress(session);
        }
    }

    public void Setup(ItemTable itemTable, GemTable gemTable, ItemTooltipMapper itemTooltipMapper,
        TextureCache textureCache, Localizer localizer)
    {
        _itemTable = itemTable;
        _itemTooltipMapper = itemTooltipMapper;
        _textureCache = textureCache;
        _localizer = localizer;
        _previewMapper = new BlacksmithPreviewMapper(itemTable, gemTable, itemTooltipMapper, localizer);

        Tooltip.Setup(localizer);
        localizer.LanguageChanged += Refresh;
        TreeExiting += () => localizer.LanguageChanged -= Refresh;
    }

    public void SetSession(BlacksmithSession session, CharacterInventory inventory)
    {
        _session = session;
        _inventory = inventory;

        if (!session.IsOpen)
        {
            return;
        }

        if (_shownKind != session.Kind)
        {
            BuildSlots(session.Kind);
        }

        Refresh();
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        Refresh();
    }

    public void OpenCostConfirm()
    {
        if (_session is not { IsOpen: true, Stage: BlacksmithStage.ConfirmingCost } session)
        {
            return;
        }

        var key = ForgeKindDefinition.Of(session.Kind).TextKeyPart;
        var gold = session.Cost.ToString("N0", CultureInfo.InvariantCulture);

        ConfirmPopup.Open(_localizer.Text($"blacksmith.title.{key}"),
            _localizer.Text($"blacksmith.confirm.{key}",
                new Dictionary<string, object> { ["item"] = _preview.Main?.Name ?? string.Empty, ["gold"] = gold }),
            _localizer.Text($"blacksmith.action.{key}"), false);
    }

    public void OpenCombineConfirm()
    {
        if (_session is not { IsOpen: true, Stage: BlacksmithStage.ConfirmingCombine } session || _inventory == null)
        {
            return;
        }

        ConfirmPopup.Open(_localizer.Text("blacksmith.title.combine"),
            _localizer.Text("blacksmith.combine-confirm.question", new Dictionary<string, object>
            {
                ["gem"] = _previewMapper.FindCombinedGemText(session, _inventory) ?? string.Empty,
            }),
            _localizer.Text("blacksmith.action.combine"), true);
    }

    private void OnVisibilityChanged()
    {
        if (!Visible)
        {
            ConfirmPopup.Hide();
            _hoveredSlot = null;
        }

        ShowTooltip();
    }

    private void AnswerConfirm(bool isYes)
    {
        switch (_session?.Stage)
        {
            case BlacksmithStage.ConfirmingCost:
                EmitSignal(SignalName.CostAnswered, isYes);

                break;
            case BlacksmithStage.ConfirmingCombine:
                EmitSignal(isYes ? SignalName.CombineConfirmed : SignalName.CombineCancelled);

                break;
        }
    }

    private void BuildSlots(ForgeKind kind)
    {
        foreach (var child in SlotRow.GetChildren())
        {
            SlotRow.RemoveChild(child);
            child.QueueFree();
        }

        _slots.Clear();
        _shownKind = kind;

        var definition = ForgeKindDefinition.Of(kind);

        _localizer.Bind(TitleLabel, Label.PropertyName.Text, $"blacksmith.title.{definition.TextKeyPart}");
        _localizer.Bind(ActionButton, Button.PropertyName.Text, $"blacksmith.action.{definition.TextKeyPart}");
        _localizer.Bind(HintText, Label.PropertyName.Text, $"blacksmith.hint.{definition.TextKeyPart}");

        for (var index = 0; index < definition.SlotKinds.Count; index++)
        {
            if (index > 0)
            {
                SlotRow.AddChild(new Label
                {
                    Text = "+",
                    ThemeTypeVariation = BlacksmithWindowStyle.Plus,
                    CustomMinimumSize = new Vector2(0, SlotCellHeight),
                    VerticalAlignment = VerticalAlignment.Center,
                    SizeFlagsVertical = SizeFlags.ShrinkBegin,
                    MouseFilter = MouseFilterEnum.Ignore,
                });
            }

            AddSlot(index, definition.SlotKinds[index]);
        }
    }

    private void AddSlot(int index, BlacksmithSlotKind slotKind)
    {
        var slot = SlotScene.Instantiate<BlacksmithSlot>();

        SlotRow.AddChild(slot);
        slot.Setup(_textureCache);
        _localizer.Bind(slot.Caption, Label.PropertyName.Text, $"blacksmith.slot.{SlotTextKeys[slotKind]}");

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
        if (_session is not { IsOpen: true } session || _inventory is not { } inventory || _player is not { } player
            || _slots.Count != session.Slots.Count)
        {
            return;
        }

        var slots = session.Slots;

        for (var index = 0; index < _slots.Count; index++)
        {
            var instance = slots[index].Item is { } filled ? inventory.Bag[filled.BagSlot] : null;
            var item = instance != null && _itemTable.TryGetById(instance.ItemId, out var entry) ? entry : null;

            _slots[index].ShowItem(item, item != null ? ItemTooltipMapper.RarityOf(item, instance!) : null,
                item != null ? _itemTooltipMapper.GemColorOf(item) : null);
            _slots[index].SetLocked(session.Stage == BlacksmithStage.Forging);
        }

        _preview = _previewMapper.Map(session, inventory, player, DateTimeOffset.UtcNow);

        ShowMainItemName(_preview.Main);
        FillRows(_preview.Rows);
        ShowActionBlock(session, inventory);

        Hint.Visible = _preview.Main == null;
        Progress.Visible = session.Stage == BlacksmithStage.Forging;
        ActionButton.Disabled = !session.CanSubmit(inventory);

        if (Progress.Visible)
        {
            UpdateProgress(session);
        }

        if (session.Stage is not (BlacksmithStage.ConfirmingCost or BlacksmithStage.ConfirmingCombine))
        {
            ConfirmPopup.Hide();
        }

        ShowTooltip();
    }

    private void ShowMainItemName(ItemDescription? main)
    {
        MainItemName.Visible = main != null;
        PreviewRows.Visible = main != null;

        if (main == null)
        {
            return;
        }

        MainItemName.Text = main.Name;
        MainItemName.ThemeTypeVariation = main.GemColor != null
            ? BlacksmithWindowStyle.GemMainItemName
            : BlacksmithWindowStyle.RarityMainItemNames[ItemRarityColors.KeyOf(main.Rarity)];
        MainItemName.SelfModulate = main.GemColor ?? Colors.White;
    }

    private void FillRows(IReadOnlyList<BlacksmithPreviewRow> rows)
    {
        foreach (var child in PreviewRows.GetChildren())
        {
            PreviewRows.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var row in rows)
        {
            PreviewRows.AddChild(BuildRow(row));
        }
    }

    private HBoxContainer BuildRow(BlacksmithPreviewRow row)
    {
        var line = new HBoxContainer
        {
            CustomMinimumSize = new Vector2(0, RowHeight),
            MouseFilter = MouseFilterEnum.Ignore,
        };

        line.AddThemeConstantOverride("separation", RowSeparation);
        line.AddChild(BuildRowLabel(row.Label, BlacksmithWindowStyle.RowLabel, RowLabelWidth));

        if (row.GemColor != null || row.HasEmptySocket)
        {
            var dot = new BlacksmithSocketDot();

            line.AddChild(dot);
            dot.SetGem(row.GemColor);
        }

        var value = BuildRowLabel(row.Value, row.Tone switch
        {
            BlacksmithPreviewRowTone.Tertiary => BlacksmithWindowStyle.TertiaryRowValue,
            BlacksmithPreviewRowTone.Changed => BlacksmithWindowStyle.ChangedRowValue,
            _ => BlacksmithWindowStyle.RowValue,
        }, 0);

        value.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        line.AddChild(value);

        if (row.Next is { } next)
        {
            line.AddChild(BuildRowLabel(ChangeArrowIcon, BlacksmithWindowStyle.ChangeArrow, 0));
            line.AddChild(BuildRowLabel(next, BlacksmithWindowStyle.ChangedRowValue, 0));
        }

        Callable.From(() => FitRowValue(line, value)).CallDeferred();

        return line;
    }

    private static Label BuildRowLabel(string text, StringName variation, int width)
    {
        return new Label
        {
            Text = text,
            ThemeTypeVariation = variation,
            CustomMinimumSize = new Vector2(width, 0),
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private void FitRowValue(HBoxContainer line, Label value)
    {
        if (!IsInstanceValid(line) || !IsInstanceValid(value))
        {
            return;
        }

        var used = 0f;

        foreach (var child in line.GetChildren())
        {
            if (child is Control control && control != value)
            {
                used += control.GetCombinedMinimumSize().X + RowSeparation;
            }
        }

        var room = Math.Max(0f, PreviewRows.Size.X - used);
        var width = value.GetThemeFont(FontName).GetStringSize(value.Text,
            fontSize: value.GetThemeFontSize(FontSizeName)).X;

        value.CustomMinimumSize = new Vector2(Math.Min(width, room), 0);
    }

    private void ShowActionBlock(BlacksmithSession session, CharacterInventory inventory)
    {
        var block = session.FindActionBlock(inventory);

        ActionBlockArea.Visible = block != BlacksmithActionBlock.None;
        ActionBlockText.Text = block switch
        {
            BlacksmithActionBlock.EmptyPliersSocket => _localizer.Text("blacksmith.action-block.empty-pliers-socket",
                new Dictionary<string, object> { ["number"] = session.PliersSocketNumber ?? 0 }),
            BlacksmithActionBlock.BagFull => _localizer.Text("blacksmith.action-block.bag-full"),
            _ => string.Empty,
        };
    }

    private void UpdateProgress(BlacksmithSession session)
    {
        var total = BlacksmithSession.ForgeDuration.TotalSeconds;
        var left = session.ForgeTimeLeft.TotalSeconds;

        ProgressLine.Value = total > 0 ? 1 - (left / total) : 1;
        ProgressTime.Text = _localizer.Text("blacksmith.progress.seconds",
            new Dictionary<string, object> { ["seconds"] = (int)Math.Ceiling(left) });
    }

    private ItemEntry? FindDraggedItem(DragPayload? payload)
    {
        if (payload is not { Source: DragSource.Bag or DragSource.Blacksmith } || _inventory is not { } inventory
                                                                              || payload.Slot < 0
                                                                              || payload.Slot >= inventory.Bag.Count)
        {
            return null;
        }

        return inventory.Bag[payload.Slot] is { } instance && _itemTable.TryGetById(instance.ItemId, out var item)
            ? item
            : null;
    }

    private void MarkDragTargets(BlacksmithSession session)
    {
        var viewport = GetViewport();
        var item = viewport.GuiIsDragging() ? FindDraggedItem(DragPayload.From(viewport.GuiGetDragData())) : null;
        var hovered = viewport.GuiGetHoveredControl();

        _rejectedDropSlot = null;

        for (var index = 0; index < _slots.Count; index++)
        {
            var drop = item == null || session.Stage != BlacksmithStage.ChoosingItems ? BlacksmithSlotDrop.None
                : session.Accepts(index, item) ? BlacksmithSlotDrop.Accepts
                : BlacksmithSlotDrop.Rejects;

            _slots[index].ShowDrop(drop);

            if (drop == BlacksmithSlotDrop.Rejects && hovered == _slots[index].Cell)
            {
                _rejectedDropSlot = index;
            }
        }
    }

    private Variant DragSlotItem(int index)
    {
        if (_session is not { IsOpen: true, Stage: BlacksmithStage.ChoosingItems } session
            || session.Slots[index].Item is not { } item)
        {
            return default;
        }

        var cell = _slots[index].Cell;

        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedSlot = index;

        return new DragPayload { Source = DragSource.Blacksmith, Slot = item.BagSlot, ItemId = item.ItemId };
    }

    private bool CanDropOn(int index, DragPayload? payload)
    {
        return _session is { } session && FindDraggedItem(payload) is { } item && session.Accepts(index, item);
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

        if (!isDropped && _rejectedDropSlot is { } rejectedSlot && _session is { IsOpen: true } session
            && rejectedSlot < session.Slots.Count)
        {
            EmitSignal(SignalName.SlotRejected,
                _localizer.Text($"blacksmith.slot-rejection.{SlotTextKeys[session.Slots[rejectedSlot].Kind]}"));
        }

        _draggedSlot = null;
        _rejectedDropSlot = null;

        foreach (var slot in _slots)
        {
            slot.ShowDrop(BlacksmithSlotDrop.None);
        }
    }

    private void ClickSlot(int index, InputEvent received)
    {
        if (received is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
        {
            return;
        }

        _slots[index].Cell.AcceptEvent();

        if (_session is { IsOpen: true, Stage: BlacksmithStage.ChoosingItems } session
            && session.Slots[index].Item != null)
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
            || index >= session.Slots.Count || index >= _slots.Count
            || session.Slots[index].Item is not { } filled || _inventory.Bag[filled.BagSlot] is not { } instance
            || !_itemTable.TryGetById(instance.ItemId, out var item))
        {
            Tooltip.Hide();

            return;
        }

        Tooltip.ShowItem(_itemTooltipMapper.Map(item, instance, ItemPlace.Bag, _player, DateTimeOffset.UtcNow), [],
            _slots[index].Cell.GetGlobalRect());
    }
}
