using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Hotbars;

public partial class HotbarView : Control
{
    private const string RefusedKey = "hotbar.refused";

    private static readonly string[] SecondBarKeys = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "="];

    private readonly List<HotbarSlotCell> _mainSlots = [];

    private readonly List<HotbarSlotCell> _secondSlots = [];

    private Hotbar _bar = null!;

    private SkillTable _skills = null!;

    private Localizer _localizer = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private int? _draggedIndex;

    private CharacterState? _player;

    private SkillStateList _skillStates = new(new SkillStateTable([]));

    private Func<int>? _hoveredIndexOf;

    private HotbarSlotCell? _hoveredSlot;

    [Signal]
    public delegate void SlotRefusedEventHandler(string text);

    [Export] public Container MainRow { get; set; } = null!;

    [Export] public Container SecondRow { get; set; } = null!;

    [Export] public PackedScene SlotScene { get; set; } = null!;

    [Export] public Label PageLabel { get; set; } = null!;

    [Export] public Button PreviousPageButton { get; set; } = null!;

    [Export] public Button NextPageButton { get; set; } = null!;

    [Export] public SkillTooltip Tooltip { get; set; } = null!;

    [Export] public ItemTooltipGroup ItemTooltip { get; set; } = null!;

    public bool IsOnShip { get; set; }

    public IReadOnlyList<HotbarSlotCell> MainSlots => _mainSlots;

    public IReadOnlyList<HotbarSlotCell> SecondSlots => _secondSlots;

    public override void _Ready()
    {
        PreviousPageButton.Pressed += () => _bar.ChangePage(_bar.Page - 1);
        NextPageButton.Pressed += () => _bar.ChangePage(_bar.Page + 1);
    }

    public override void _Process(double delta)
    {
        var now = DateTime.UtcNow;

        for (var position = 0; position < _mainSlots.Count; position++)
        {
            _mainSlots[position].SetCooldown(_bar.MeasureCooldown(_bar.ToMainBarIndex(position), now));
            _secondSlots[position].SetCooldown(_bar.MeasureCooldown(_bar.ToSecondBarIndex(position), now));
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
        {
            ClearDraggedOut();
        }
    }

    public void Setup(Hotbar bar, SkillTable skills, ItemTooltipMapper itemTooltipMapper,
        TextureCache textureCache, Localizer localizer)
    {
        _bar = bar;
        _skills = skills;
        _itemTooltipMapper = itemTooltipMapper;
        _localizer = localizer;
        Tooltip.Setup(localizer);
        ItemTooltip.Setup(localizer);

        for (var position = 0; position < Hotbar.PageSize; position++)
        {
            var place = position;

            _mainSlots.Add(AddSlot(MainRow, textureCache, $"F{position + 1}", () => bar.ToMainBarIndex(place)));
            _secondSlots.Add(AddSlot(SecondRow, textureCache, SecondBarKeys[position],
                () => bar.ToSecondBarIndex(place)));
        }

        bar.Changed += UpdateSlots;
        UpdateSlots();
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;
        UpdateSlots();
    }

    public void SetSkillStates(SkillStateList states)
    {
        _skillStates = states;
        UpdateSlots();
    }

    private HotbarSlotCell AddSlot(Container row, TextureCache textureCache, string key, Func<int> indexOf)
    {
        var slot = SlotScene.Instantiate<HotbarSlotCell>();

        row.AddChild(slot);
        slot.Setup(textureCache, key);
        slot.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => DragSlot(slot, indexOf())),
            Callable.From<Vector2, Variant, bool>((_, data) => CanDropOnSlot(DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropOnSlot(DragPayload.From(data), indexOf())));
        slot.GuiInput += received => ClickSlot(slot, indexOf(), received);
        slot.MouseEntered += () => HoverSlot(slot, indexOf);
        slot.MouseExited += () => HoverSlot(null, null);

        return slot;
    }

    private void UpdateSlots()
    {
        for (var position = 0; position < Hotbar.PageSize; position++)
        {
            UpdateSlot(_mainSlots[position], _bar.ToMainBarIndex(position));
            UpdateSlot(_secondSlots[position], _bar.ToSecondBarIndex(position));
        }

        UpdateTooltip();

        PageLabel.Text = (_bar.Page + 1).ToString(CultureInfo.InvariantCulture);
        PreviousPageButton.Disabled = _bar.Page == 0;
        NextPageButton.Disabled = _bar.Page == Hotbar.PageCount - 1;
    }

    private void UpdateSlot(HotbarSlotCell slot, int index)
    {
        var skill = _bar.FindSkill(index);
        var item = _bar.FindItem(index);
        var bagSkill = _bar.FindBagSkill(index);

        slot.SetIcon(item?.IconPath ?? skill?.IconPath, item != null);
        slot.SetCount(_bar.CountItem(index));
        slot.SetDisabled(bagSkill != null && SkillBag.IsDisabled(skill!, bagSkill));
        slot.SetLowSp(bagSkill != null && bagSkill.SpCost > _player?.Sp);
        slot.SetArmed(_bar.ArmedSlot == index);
        slot.ToggleFrame.Visible = _bar.IsToggled(index, _skillStates);
    }

    private void HoverSlot(HotbarSlotCell? slot, Func<int>? indexOf)
    {
        _hoveredSlot = slot;
        _hoveredIndexOf = indexOf;
        UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        var index = _hoveredIndexOf?.Invoke();
        var skill = index is { } skillIndex ? _bar.FindSkill(skillIndex) : null;
        var bagSkill = index is { } bagSkillIndex ? _bar.FindBagSkill(bagSkillIndex) : null;
        var item = index is { } itemIndex ? _bar.FindItem(itemIndex) : null;
        var bagItem = index is { } bagItemIndex ? _bar.FindBagItem(bagItemIndex) : null;

        if (_hoveredSlot != null && skill != null && bagSkill != null)
        {
            ItemTooltip.Hide();
            Tooltip.ShowSkill(skill, bagSkill, _player?.Job ?? 0, IsOnShip, _hoveredSlot.GetGlobalRect(),
                _skillStates.HasToggleState(skill));
        }
        else if (_hoveredSlot != null && item != null && bagItem != null && _player != null)
        {
            Tooltip.Hide();
            ItemTooltip.ShowItem(_itemTooltipMapper.Map(item, bagItem, ItemPlace.Bag, _player, DateTimeOffset.UtcNow),
                [], _hoveredSlot.GetGlobalRect());
        }
        else
        {
            Tooltip.Hide();
            ItemTooltip.Hide();
        }
    }

    private void ClickSlot(HotbarSlotCell slot, int index, InputEvent received)
    {
        if (received is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left or MouseButton.Right }
                release && new Rect2(Vector2.Zero, slot.Size).HasPoint(release.Position))
        {
            _bar.Use(index, release.ButtonIndex == MouseButton.Right);
        }
    }

    private Variant DragSlot(HotbarSlotCell slot, int index)
    {
        if (_bar.FindSkill(index) == null && _bar.FindItem(index) == null)
        {
            return default;
        }

        _bar.StartDrag(index);
        _draggedIndex = index;
        slot.SetDragPreview(new DragIcon(slot.Icon));

        return new DragPayload { Source = DragSource.Hotbar, Slot = index };
    }

    private static bool CanDropOnSlot(DragPayload? payload)
    {
        return payload is { Source: DragSource.SkillWindow or DragSource.Hotbar or DragSource.Bag };
    }

    private void DropOnSlot(DragPayload? payload, int index)
    {
        if (payload is { Source: DragSource.Hotbar })
        {
            _bar.Move(payload.Slot, index);
        }
        else if (payload is { Source: DragSource.Bag })
        {
            _bar.PutItem(index, payload.Slot);
        }
        else if (payload is { Source: DragSource.SkillWindow } && !_bar.PutSkill(index, payload.SkillId)
                 && _skills.TryGetById(payload.SkillId, out var skill))
        {
            EmitSignal(SignalName.SlotRefused,
                _localizer.Text(RefusedKey, new Dictionary<string, object> { ["name"] = skill.Name }));
        }
    }

    private void ClearDraggedOut()
    {
        var viewport = GetViewport();

        if (_draggedIndex is { } index && !viewport.GuiIsDragSuccessful() && viewport.GuiGetHoveredControl() == null)
        {
            _bar.Clear(index);
        }

        _draggedIndex = null;
    }
}
