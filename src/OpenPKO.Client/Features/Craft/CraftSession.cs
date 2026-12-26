using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Craft;

public class CraftSession
{
    public const int FairyTypeId = 59;

    public const int FirstCatalystId = 2_625;

    private const int LastCatalystId = 2_639;

    private const int BetCount = 2;

    private static readonly HashSet<int> EquipmentTypeIds = [1, 2, 3, 4, 7, 9, 11, 20, 22, 23, 24, 27];

    private CraftSkillDefinition? _definition;

    private CraftSlotItem?[] _items = [];

    private StartCraftCommand? _unansweredStart;

    public bool IsOpen => _definition != null;

    public CraftSkill Skill { get; private set; }

    public uint NpcId { get; private set; }

    public CraftStage Stage { get; private set; }

    public TimeSpan RunTime { get; private set; }

    public TimeSpan RunTimeLeft { get; private set; }

    public string RunText { get; private set; } = string.Empty;

    public int RepeatCount { get; private set; } = 1;

    public CraftResult? Result { get; private set; }

    public CraftResult? GameResult { get; private set; }

    public CraftSkillDefinition? Definition => _definition;

    public IReadOnlyList<CraftSlotState> Slots => _definition is { } definition
        ? definition.SlotKinds.Select((kind, index) => new CraftSlotState(kind, _items[index])).ToArray()
        : [];

    public IReadOnlyList<int> UsedBagSlots => _items.OfType<CraftSlotItem>().Select(item => item.BagSlot).ToArray();

    public bool HasRepeatCount => _definition is { HasRepeatCount: true };

    public bool AreSlotsLocked => IsOpen && Stage != CraftStage.Filling;

    public bool CanStart => IsFilling && _items.Any(item => item != null);

    public bool CanClose => IsOpen && Stage is CraftStage.Filling or CraftStage.WaitingForResult;

    private bool IsFilling => IsOpen && Stage == CraftStage.Filling;

    private bool IsRunning => IsOpen && Stage == CraftStage.Running;

    private bool IsWaitingForRun => IsOpen && Stage == CraftStage.WaitingForRun;

    private int BlueprintIndex => _definition?.SlotKinds.ToList().IndexOf(CraftSlotKind.Blueprint) ?? -1;

    public bool Open(CraftSkill skill, uint npcId)
    {
        if (CraftSkillDefinition.Find(skill) is not { } definition)
        {
            return false;
        }

        _definition = definition;
        _items = new CraftSlotItem?[definition.SlotKinds.Count];
        Skill = skill;
        NpcId = npcId;
        Stage = CraftStage.Filling;
        RepeatCount = 1;
        Result = null;
        GameResult = null;
        ResetRun();

        return true;
    }

    public CraftSlotCheck Check(int slotIndex, ItemEntry item, CharacterInventory inventory)
    {
        if (!IsFilling || _definition is not { } definition || slotIndex < 0 || slotIndex >= _items.Length)
        {
            return CraftSlotCheck.Rejects;
        }

        var kind = definition.SlotKinds[slotIndex];

        if (kind != CraftSlotKind.Blueprint && definition.BlueprintItemId != null && FindBlueprint(inventory) == null)
        {
            return CraftSlotCheck.NeedsBlueprint;
        }

        return Fits(slotIndex, item, inventory) ? CraftSlotCheck.Accepts : CraftSlotCheck.Rejects;
    }

    public CraftSlotCheck Put(int slotIndex, int bagSlot, CharacterInventory inventory, ItemTable items)
    {
        if (FindBagItem(bagSlot, inventory, items) is not { } item)
        {
            return CraftSlotCheck.Rejects;
        }

        var check = Check(slotIndex, item, inventory);

        if (check != CraftSlotCheck.Accepts)
        {
            return check;
        }

        for (var index = 0; index < _items.Length; index++)
        {
            if (_items[index]?.BagSlot == bagSlot)
            {
                _items[index] = null;
            }
        }

        _items[slotIndex] = new CraftSlotItem(bagSlot, item.Id);
        GameResult = null;

        return CraftSlotCheck.Accepts;
    }

    public CraftSlotCheck PutInFreeSlot(int bagSlot, CharacterInventory inventory, ItemTable items)
    {
        if (!IsFilling || UsedBagSlots.Contains(bagSlot) || FindBagItem(bagSlot, inventory, items) is not { } item)
        {
            return CraftSlotCheck.Rejects;
        }

        var result = CraftSlotCheck.Rejects;

        for (var index = 0; index < _items.Length; index++)
        {
            if (_items[index] != null)
            {
                continue;
            }

            switch (Check(index, item, inventory))
            {
                case CraftSlotCheck.Accepts:
                    return Put(index, bagSlot, inventory, items);
                case CraftSlotCheck.NeedsBlueprint:
                    result = CraftSlotCheck.NeedsBlueprint;
                    break;
            }
        }

        return result;
    }

    public bool Take(int slotIndex)
    {
        if (!IsFilling || slotIndex < 0 || slotIndex >= _items.Length || _items[slotIndex] == null)
        {
            return false;
        }

        if (_definition!.SlotKinds[slotIndex] == CraftSlotKind.Blueprint)
        {
            Array.Clear(_items);
        }
        else
        {
            _items[slotIndex] = null;
        }

        GameResult = null;

        return true;
    }

    public void ClearChangedItems(CharacterInventory inventory)
    {
        if (!IsFilling)
        {
            return;
        }

        for (var index = 0; index < _items.Length; index++)
        {
            if (_items[index] is { } item && inventory.Bag[item.BagSlot]?.ItemId != item.ItemId)
            {
                _items[index] = null;
            }
        }

        if (_definition!.BlueprintItemId != null && FindBlueprint(inventory) == null)
        {
            Array.Clear(_items);
        }
    }

    public CraftMaterialCount? CountMaterial(int slotIndex, CharacterInventory inventory)
    {
        if (MaterialOf(slotIndex, inventory) is not { } material)
        {
            return null;
        }

        var inBag = inventory.Bag.Where(item => item?.ItemId == material.ItemId).Sum(item => item!.Count);

        return new CraftMaterialCount(inBag, material.Count * RepeatCount);
    }

    public bool AddRun()
    {
        if (!IsFilling || !HasRepeatCount)
        {
            return false;
        }

        RepeatCount++;

        return true;
    }

    public bool RemoveRun()
    {
        if (!IsFilling || !HasRepeatCount || RepeatCount <= 1)
        {
            return false;
        }

        RepeatCount--;

        return true;
    }

    public IReadOnlyList<IServerCommand> Start()
    {
        if (!CanStart)
        {
            return [];
        }

        Result = null;
        GameResult = null;

        return [EnterWaitingForRun()];
    }

    public IReadOnlyList<IServerCommand> ReceiveRun(CraftRunStartedEvent started)
    {
        if (_unansweredStart is not { } start || start.Skill != started.Skill)
        {
            return [];
        }

        _unansweredStart = null;

        if (!IsWaitingForRun)
        {
            return [new FinishCraftCommand(start.Skill, start.NpcId, start.BagSlots, TimeoutAnswerOf(start.Skill))];
        }

        Result = null;
        GameResult = null;
        RunTime = started.RunTime;
        RunTimeLeft = started.RunTime;
        RunText = started.Text;
        Stage = CraftStage.Running;

        return [];
    }

    public bool ReceiveRejection(CraftRunRejectedEvent rejected)
    {
        if (_unansweredStart is not { } start || start.Skill != rejected.Skill)
        {
            return false;
        }

        _unansweredStart = null;

        return StopWaitingForRun();
    }

    public bool ReceiveNotice()
    {
        return StopWaitingForRun();
    }

    public IReadOnlyList<IServerCommand> TickRun(TimeSpan elapsed)
    {
        if (!IsRunning)
        {
            return [];
        }

        RunTimeLeft = elapsed < RunTimeLeft ? RunTimeLeft - elapsed : TimeSpan.Zero;

        return RunTimeLeft > TimeSpan.Zero ? [] : [EnterWaitingForResult(TimeoutAnswer())];
    }

    public IReadOnlyList<IServerCommand> Stop()
    {
        return IsRunning && _definition!.HasStop ? [EnterWaitingForResult(StopAnswer())] : [];
    }

    public IReadOnlyList<IServerCommand> Bet(bool isBig)
    {
        return IsRunning && _definition!.AnswerKind == CraftAnswerKind.Bet
            ? [EnterWaitingForResult(isBig ? CraftRequestLayout.BigBet : CraftRequestLayout.SmallBet)]
            : [];
    }

    public IReadOnlyList<IServerCommand> ReceiveResult(CraftFinishedEvent finished, CharacterInventory inventory,
        ItemTable items)
    {
        if (!IsOpen || Stage != CraftStage.WaitingForResult || finished.Skill != Skill)
        {
            return [];
        }

        var isSuccess = finished.ProductBagSlot != null;

        Result = new CraftResult(isSuccess, _definition!.HasProduct ? finished.ProductBagSlot : null, finished.Text);
        GameResult = Result;
        Stage = CraftStage.Filling;
        ResetRun();
        PutBack(inventory, items);

        if (isSuccess && RepeatCount > 1 && CanStart)
        {
            RepeatCount--;

            return [EnterWaitingForRun()];
        }

        RepeatCount = 1;

        return [];
    }

    public IReadOnlyList<IServerCommand> Close()
    {
        return CanClose ? CloseByTrigger() : [];
    }

    public IReadOnlyList<IServerCommand> CloseByTrigger()
    {
        return IsOpen ? [..CloseWithoutUnlock(), new UnlockCraftCommand()] : [];
    }

    public IReadOnlyList<IServerCommand> CloseWithoutUnlock()
    {
        IReadOnlyList<IServerCommand> commands = IsRunning ? [EnterWaitingForResult(TimeoutAnswer())] : [];

        ClearWindow();

        return commands;
    }

    public IReadOnlyList<IServerCommand> Discard()
    {
        _unansweredStart = null;

        ClearWindow();

        return [];
    }

    private bool StopWaitingForRun()
    {
        if (!IsWaitingForRun)
        {
            return false;
        }

        Stage = CraftStage.Filling;
        RepeatCount = 1;
        ResetRun();

        return true;
    }

    private void ClearWindow()
    {
        _definition = null;
        _items = [];
        Stage = CraftStage.Filling;
        RepeatCount = 1;
        Result = null;
        GameResult = null;
        ResetRun();
    }

    private StartCraftCommand EnterWaitingForRun()
    {
        Stage = CraftStage.WaitingForRun;
        _unansweredStart = new StartCraftCommand(Skill, NpcId, BagSlots());

        return _unansweredStart;
    }

    private FinishCraftCommand EnterWaitingForResult(int? answer)
    {
        Stage = CraftStage.WaitingForResult;

        return new FinishCraftCommand(Skill, NpcId, BagSlots(), answer);
    }

    private int? StopAnswer()
    {
        return _definition!.AnswerKind == CraftAnswerKind.Percent && RunTime > TimeSpan.Zero
            ? (int)((RunTime - RunTimeLeft) / RunTime * CraftRequestLayout.FullPercent)
            : TimeoutAnswer();
    }

    private int? TimeoutAnswer()
    {
        return TimeoutAnswerOf(Skill);
    }

    private int? TimeoutAnswerOf(CraftSkill skill)
    {
        return CraftRequestLayout.Of(skill).AnswerKind switch
        {
            CraftAnswerKind.Percent => CraftRequestLayout.FullPercent,
            CraftAnswerKind.Bet => Random.Shared.Next(BetCount),
            _ => null,
        };
    }

    private int?[] BagSlots()
    {
        return _items.Select(item => item?.BagSlot).ToArray();
    }

    private void ResetRun()
    {
        RunTime = TimeSpan.Zero;
        RunTimeLeft = TimeSpan.Zero;
        RunText = string.Empty;
    }

    private void PutBack(CharacterInventory inventory, ItemTable items)
    {
        var taken = _items.ToArray();
        var blueprintIndex = BlueprintIndex;

        Array.Clear(_items);

        if (blueprintIndex >= 0)
        {
            _items[blueprintIndex] = taken[blueprintIndex];

            if (FindBlueprint(inventory) is not { UsesLeft: > 0 })
            {
                Array.Clear(_items);

                return;
            }
        }

        for (var index = 0; index < taken.Length; index++)
        {
            if (index != blueprintIndex && taken[index] is { } item
                                        && FindBagItem(item.BagSlot, inventory, items) is { } entry
                                        && Fits(index, entry, inventory))
            {
                _items[index] = new CraftSlotItem(item.BagSlot, entry.Id);
            }
        }
    }

    public Blueprint? FindBlueprint(CharacterInventory inventory)
    {
        var index = BlueprintIndex;

        return index >= 0 && _items[index] is { } blueprint && inventory.Bag[blueprint.BagSlot] is { } instance
               && instance.ItemId == _definition!.BlueprintItemId
            ? Blueprint.Read(instance)
            : null;
    }

    public BlueprintMaterial? MaterialOf(int slotIndex, CharacterInventory inventory)
    {
        if (_definition is not { } definition || slotIndex < 0 || slotIndex >= _items.Length
            || definition.SlotKinds[slotIndex] != CraftSlotKind.Material
            || FindBlueprint(inventory) is not { } blueprint)
        {
            return null;
        }

        var material = definition.SlotKinds.Take(slotIndex).Count(kind => kind == CraftSlotKind.Material);

        return material < blueprint.Materials.Count ? blueprint.Materials[material] : null;
    }

    private bool Fits(int slotIndex, ItemEntry item, CharacterInventory inventory)
    {
        var definition = _definition!;

        return definition.SlotKinds[slotIndex] switch
        {
            CraftSlotKind.Fairy => item.TypeId == FairyTypeId,
            CraftSlotKind.Blueprint => item.Id == definition.BlueprintItemId,
            CraftSlotKind.Tool => item.Id == definition.ToolItemId,
            CraftSlotKind.Material => MaterialOf(slotIndex, inventory)?.ItemId == item.Id,
            CraftSlotKind.Equipment => EquipmentTypeIds.Contains(item.TypeId),
            CraftSlotKind.Catalyst => item.Id is >= FirstCatalystId and <= LastCatalystId,
            _ => false,
        };
    }

    private static ItemEntry? FindBagItem(int bagSlot, CharacterInventory inventory, ItemTable items)
    {
        return bagSlot >= 0 && bagSlot < inventory.BagCapacity && inventory.Bag[bagSlot] is { } instance
                                                               && items.TryGetById(instance.ItemId, out var item)
            ? item
            : null;
    }
}
