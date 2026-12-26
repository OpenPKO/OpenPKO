using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Hotbars;

public class Hotbar
{
    public const int SlotCount = SetHotbarSlotCommand.SlotCount;

    public const int PageSize = 12;

    public const int PageCount = 2;

    public const int SecondBarStart = PageSize * PageCount;

    private readonly HotbarSlot[] _slots = Enumerable.Repeat(HotbarSlot.Empty, SlotCount).ToArray();

    private readonly HotbarSlot[] _sentSlots = Enumerable.Repeat(HotbarSlot.Empty, SlotCount).ToArray();

    private readonly SkillTable _skills;

    private readonly SkillBag _skillBag;

    private readonly ArmedSkill _armedSkill;

    private readonly Action<int> _useSkill;

    private readonly ItemTable _items;

    private readonly CharacterInventory _inventory;

    private readonly Action<int, bool> _useItem;

    private readonly Action<IServerCommand> _send;

    private uint _playerId;

    private BagItem?[] _seenBag = [];

    private int? _usedBagSlot;

    public Hotbar(SkillTable skills, SkillBag skillBag, ArmedSkill armedSkill, Action<int> useSkill,
        ItemTable items, CharacterInventory inventory, Action<int, bool> useItem, Action<IServerCommand> send)
    {
        _skills = skills ?? throw new ArgumentNullException(nameof(skills));
        _skillBag = skillBag ?? throw new ArgumentNullException(nameof(skillBag));
        _armedSkill = armedSkill ?? throw new ArgumentNullException(nameof(armedSkill));
        _useSkill = useSkill ?? throw new ArgumentNullException(nameof(useSkill));
        _items = items ?? throw new ArgumentNullException(nameof(items));
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        _useItem = useItem ?? throw new ArgumentNullException(nameof(useItem));
        _send = send ?? throw new ArgumentNullException(nameof(send));

        skillBag.Changed += () => Changed?.Invoke();
        armedSkill.Changed += FollowArmedSkill;
    }

    public event Action? Changed;

    public IReadOnlyList<HotbarSlot> Slots => _slots;

    public int Page { get; private set; }

    public int? ArmedSlot { get; private set; }

    public static HotbarSlotType ToHotbarSlotType(SkillCategory category)
    {
        return category switch
        {
            SkillCategory.Fight => HotbarSlotType.FightSkill,
            SkillCategory.Sail => HotbarSlotType.SailSkill,
            _ => HotbarSlotType.LifeSkill,
        };
    }

    public void Load(uint playerId, IReadOnlyList<HotbarSlot> slots)
    {
        _playerId = playerId;

        _seenBag = _inventory.Bag.ToArray();

        for (var index = 0; index < SlotCount; index++)
        {
            _slots[index] = index < slots.Count ? slots[index] : HotbarSlot.Empty;
            _sentSlots[index] = _slots[index];

            if ((IsSkill(_slots[index]) && _skillBag.Find(_slots[index].GridId) == null)
                || (_slots[index].Type == HotbarSlotType.Item && FindBagItem(index) == null))
            {
                _slots[index] = HotbarSlot.Empty;
                Send(index);
            }
        }

        FollowArmedSkill();
        Changed?.Invoke();
    }

    public SkillEntry? FindSkill(int index)
    {
        var slot = _slots[index];

        return IsSkill(slot) && _skillBag.Find(slot.GridId) != null
                                 && _skills.TryGetById(slot.GridId, out var skill)
            ? skill
            : null;
    }

    public BagSkill? FindBagSkill(int index)
    {
        return FindSkill(index) is { } skill ? _skillBag.Find(skill.Id) : null;
    }

    public BagItem? FindBagItem(int index)
    {
        var slot = _slots[index];

        return slot.Type == HotbarSlotType.Item ? FindBagItem(_inventory.Bag, slot.GridId) : null;
    }

    public ItemEntry? FindItem(int index)
    {
        return FindBagItem(index) is { } bagItem && _items.TryGetById(bagItem.ItemId, out var item) ? item : null;
    }

    public int CountItem(int index)
    {
        return FindItem(index) is { } item
            ? _inventory.Bag.Where(stack => stack?.ItemId == item.Id).Sum(stack => stack!.Count)
            : 0;
    }

    public float MeasureCooldown(int index, DateTime now)
    {
        if (FindSkill(index) is { } skill)
        {
            return _skillBag.CooldownClock.MeasureLeft(skill.Id, now);
        }

        return FindItem(index) is { } item ? _inventory.CooldownLeftOf(item, _skillBag.CooldownClock, now) : 0f;
    }

    public bool IsToggled(int index, SkillStateList states)
    {
        if (FindSkill(index) is { } skill)
        {
            return states.HasToggleState(skill);
        }

        return FindItem(index) is { } item && states.FindChargedSlots(_inventory.Equipment, _items)
            .Any(slot => _inventory.Equipment[(int)slot]?.ItemId == item.Id);
    }

    public void FollowBag(BagSyncType syncType)
    {
        for (var index = 0; index < SlotCount; index++)
        {
            if (_slots[index].Type == HotbarSlotType.Item)
            {
                _slots[index] = FollowItem(_slots[index], syncType);
            }
        }

        _seenBag = _inventory.Bag.ToArray();
        _usedBagSlot = null;

        if (!_inventory.IsSortingBag)
        {
            SendChangedSlots();
        }

        FollowChange();
    }

    public void SendChangedSlots()
    {
        for (var index = 0; index < SlotCount; index++)
        {
            if (_slots[index] != _sentSlots[index])
            {
                Send(index);
            }
        }
    }

    public bool PutItem(int index, int bagSlot)
    {
        if (FindBagItem(_inventory.Bag, bagSlot) == null)
        {
            return false;
        }

        var slot = new HotbarSlot(HotbarSlotType.Item, bagSlot);

        if (_slots[index] != slot)
        {
            _slots[index] = slot;
            Send(index);
            FollowChange();
        }

        return true;
    }

    public bool PutSkill(int index, int skillId)
    {
        if (!_skills.TryGetById(skillId, out var skill) || skill.Type == SkillType.Passive)
        {
            return false;
        }

        var slot = new HotbarSlot(ToHotbarSlotType(skill.Category), skill.Id);

        if (_slots[index] != slot)
        {
            _slots[index] = slot;
            Send(index);
            FollowChange();
        }

        return true;
    }

    public void Move(int source, int target)
    {
        if (source == target)
        {
            return;
        }

        (_slots[source], _slots[target]) = (_slots[target], _slots[source]);
        Send(target);
        Send(source);
        FollowChange();
    }

    public void Clear(int index)
    {
        if (_slots[index] == HotbarSlot.Empty)
        {
            return;
        }

        _slots[index] = HotbarSlot.Empty;
        Send(index);
        FollowChange();
    }

    public void StartDrag(int index)
    {
        if (_armedSkill.Skill is { } armed && FindSkill(index)?.Id == armed.Id)
        {
            _armedSkill.Cancel();
        }
    }

    public void Use(int index, bool isSecondSlot = false)
    {
        if (FindItem(index) != null)
        {
            _usedBagSlot = _slots[index].GridId;
            _useItem(_slots[index].GridId, isSecondSlot);

            return;
        }

        if (FindSkill(index) is not { } skill)
        {
            return;
        }

        if (ArmedSlot == index && _armedSkill.Skill?.Id == skill.Id)
        {
            _armedSkill.Cancel();

            return;
        }

        _useSkill(skill.Id);

        if (_armedSkill.Skill?.Id == skill.Id && ArmedSlot != index)
        {
            ArmedSlot = index;
            Changed?.Invoke();
        }
    }

    public void ChangePage(int page)
    {
        if (page is >= 0 and < PageCount && page != Page)
        {
            Page = page;
            Changed?.Invoke();
        }
    }

    public void TurnPage()
    {
        ChangePage((Page + 1) % PageCount);
    }

    public int ToMainBarIndex(int position)
    {
        return Page * PageSize + position;
    }

    public int ToSecondBarIndex(int position)
    {
        return SecondBarStart + position;
    }

    private static bool IsSkill(HotbarSlot slot)
    {
        return slot.Type is HotbarSlotType.FightSkill or HotbarSlotType.LifeSkill or HotbarSlotType.SailSkill;
    }

    private static BagItem? FindBagItem(IReadOnlyList<BagItem?> bag, int bagSlot)
    {
        return bagSlot >= 0 && bagSlot < bag.Count ? bag[bagSlot] : null;
    }

    private HotbarSlot FollowItem(HotbarSlot slot, BagSyncType syncType)
    {
        var bagSlot = slot.GridId;

        if (FindBagItem(_seenBag, bagSlot) is not { } item
            || FindBagItem(_inventory.Bag, bagSlot)?.ItemId == item.ItemId)
        {
            return slot;
        }

        if (FindLowestStack(item.ItemId, HasGrown) is { } movedTo)
        {
            return new HotbarSlot(HotbarSlotType.Item, movedTo);
        }

        if (syncType == BagSyncType.Equip && bagSlot == _usedBagSlot && FindBagItem(_inventory.Bag, bagSlot) != null)
        {
            return slot;
        }

        return syncType is BagSyncType.System or BagSyncType.ToNpc
               && FindLowestStack(item.ItemId, _ => true) is { } nextStack
            ? new HotbarSlot(HotbarSlotType.Item, nextStack)
            : HotbarSlot.Empty;
    }

    private bool HasGrown(int bagSlot)
    {
        var stack = _inventory.Bag[bagSlot]!;

        return FindBagItem(_seenBag, bagSlot) is not { } before || before.ItemId != stack.ItemId
                                                               || stack.Count > before.Count;
    }

    private int? FindLowestStack(int itemId, Func<int, bool> isWanted)
    {
        for (var bagSlot = 0; bagSlot < _inventory.Bag.Count; bagSlot++)
        {
            if (_inventory.Bag[bagSlot]?.ItemId == itemId && isWanted(bagSlot))
            {
                return bagSlot;
            }
        }

        return null;
    }

    private void Send(int index)
    {
        _sentSlots[index] = _slots[index];
        _send(new SetHotbarSlotCommand(_playerId, index, _slots[index]));
    }

    private void FollowChange()
    {
        FollowArmedSkill();
        Changed?.Invoke();
    }

    private void FollowArmedSkill()
    {
        if (ArmedSlot is { } index && FindSkill(index)?.Id != _armedSkill.Skill?.Id)
        {
            ArmedSlot = null;
            Changed?.Invoke();
        }
    }
}
