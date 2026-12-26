using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Forge.Commands;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Forge.Events;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Blacksmith;

public class BlacksmithSession
{
    public const int SocketLimit = 3;

    public const int EffectivenessLimit = 10;

    public const int FirstSocketPliersId = 1020;

    public const int SecondSocketPliersId = 6870;

    public const int ThirdSocketPliersId = 6871;

    public const int AttributeGemTypeId = 49;

    public const int RefiningGemTypeId = 50;

    private const int StabilizerTypeId = 51;

    private const int CatalystTypeId = 52;

    private const int CompositionScrollTypeId = 47;

    private const int StrengtheningScrollTypeId = 62;

    private const int StrengtheningCrystalTypeId = 63;

    private const int UpgradeStoneTypeId = 41;

    public static readonly TimeSpan ForgeDuration = TimeSpan.FromSeconds(10);

    private static readonly HashSet<int> EquipmentTypeIds =
        [1, 2, 3, 4, 7, 9, 11, 20, 22, 23, 24, 25, 26, 27, 81, 82, 83, 88];

    private static readonly int[] PliersIds = [FirstSocketPliersId, SecondSocketPliersId, ThirdSocketPliersId];

    private BlacksmithSlotItem?[] _items = [];

    public bool IsOpen { get; private set; }

    public ForgeKind Kind { get; private set; }

    public uint NpcId { get; private set; }

    public BlacksmithStage Stage { get; private set; }

    public int Cost { get; private set; }

    public TimeSpan ForgeTimeLeft { get; private set; }

    public IReadOnlyList<BlacksmithSlotState> Slots => IsOpen
        ? ForgeKindDefinition.Of(Kind).SlotKinds
            .Select((kind, index) => new BlacksmithSlotState(kind, _items[index]))
            .ToArray()
        : [];

    public bool HasAllItems => IsOpen && _items.All(item => item != null);

    public IReadOnlyList<int> UsedBagSlots =>
        _items.OfType<BlacksmithSlotItem>().Select(item => item.BagSlot).ToArray();

    public int? PliersSocketNumber => IsOpen && FindSlotIndex(BlacksmithSlotKind.Pliers) is { } index
                                       && _items[index] is { } pliers
        ? FindPliersSocket(pliers.ItemId)
        : null;

    public void Open(ForgeKind kind, uint npcId)
    {
        Kind = kind;
        NpcId = npcId;
        _items = new BlacksmithSlotItem?[ForgeKindDefinition.Of(kind).SlotKinds.Count];
        Stage = BlacksmithStage.ChoosingItems;
        IsOpen = true;
    }

    public bool Accepts(int slotIndex, ItemEntry item)
    {
        return IsChoosingItems && slotIndex >= 0 && slotIndex < _items.Length
               && Fits(ForgeKindDefinition.Of(Kind).SlotKinds[slotIndex], item);
    }

    public bool CanSubmit(CharacterInventory inventory)
    {
        return IsChoosingItems && HasAllItems && FindActionBlock(inventory) == BlacksmithActionBlock.None;
    }

    public BlacksmithActionBlock FindActionBlock(CharacterInventory inventory)
    {
        if (!HasAllItems || PliersSocketNumber is not { } socket
            || FindSlotIndex(BlacksmithSlotKind.Equipment) is not { } index
            || inventory.Bag[_items[index]!.BagSlot] is not { } equipment)
        {
            return BlacksmithActionBlock.None;
        }

        if (ItemGemSockets.Read(equipment.ForgeParameter).Gems[socket - 1] == null)
        {
            return BlacksmithActionBlock.EmptyPliersSocket;
        }

        return inventory.HasFreeBagSlot ? BlacksmithActionBlock.None : BlacksmithActionBlock.BagFull;
    }

    public IReadOnlyList<IServerCommand> Submit(CharacterInventory inventory)
    {
        if (!CanSubmit(inventory))
        {
            return [];
        }

        if (Kind == ForgeKind.Combine)
        {
            Stage = BlacksmithStage.ConfirmingCombine;

            return [];
        }

        return [BuildSubmitCommand()];
    }

    public IReadOnlyList<IServerCommand> ConfirmCombine()
    {
        if (!IsOpen || Stage != BlacksmithStage.ConfirmingCombine)
        {
            return [];
        }

        if (!HasAllItems)
        {
            Stage = BlacksmithStage.ChoosingItems;

            return [];
        }

        return [BuildSubmitCommand()];
    }

    public void CancelCombine()
    {
        if (IsOpen && Stage == BlacksmithStage.ConfirmingCombine)
        {
            Stage = BlacksmithStage.ChoosingItems;
        }
    }

    public bool ReceiveCost(ForgeCostAskedEvent asked)
    {
        if (!IsOpen || Stage != BlacksmithStage.WaitingForCost || asked.Kind != Kind)
        {
            return false;
        }

        Cost = asked.Cost;
        Stage = BlacksmithStage.ConfirmingCost;

        return true;
    }

    public IReadOnlyList<IServerCommand> AcceptCost()
    {
        if (!IsOpen || Stage != BlacksmithStage.ConfirmingCost)
        {
            return [];
        }

        if (Kind == ForgeKind.Forge)
        {
            ForgeTimeLeft = ForgeDuration;
            Stage = BlacksmithStage.Forging;

            return [];
        }

        Stage = BlacksmithStage.WaitingForResult;

        return [new AnswerForgeCostCommand(true)];
    }

    public IReadOnlyList<IServerCommand> DeclineCost()
    {
        return IsOpen && Stage == BlacksmithStage.ConfirmingCost ? Close() : [];
    }

    public IReadOnlyList<IServerCommand> TickForging(TimeSpan elapsed)
    {
        if (!IsOpen || Stage != BlacksmithStage.Forging)
        {
            return [];
        }

        ForgeTimeLeft = elapsed < ForgeTimeLeft ? ForgeTimeLeft - elapsed : TimeSpan.Zero;

        if (ForgeTimeLeft > TimeSpan.Zero)
        {
            return [];
        }

        Stage = BlacksmithStage.WaitingForResult;

        return [new AnswerForgeCostCommand(true)];
    }

    public void ClearChangedItems(CharacterInventory inventory)
    {
        for (var index = 0; index < _items.Length; index++)
        {
            if (_items[index] is { } item && inventory.Bag[item.BagSlot]?.ItemId != item.ItemId)
            {
                _items[index] = null;
            }
        }
    }

    public bool ReceiveRejection(ForgeRejectedEvent rejected)
    {
        if (!IsOpen || rejected.Kind != Kind
            || Stage is BlacksmithStage.ChoosingItems or BlacksmithStage.ConfirmingCombine)
        {
            return false;
        }

        Cost = 0;
        ForgeTimeLeft = TimeSpan.Zero;
        Stage = BlacksmithStage.ChoosingItems;

        return true;
    }

    public IReadOnlyList<IServerCommand> ReceiveResult(ForgeFinishedEvent finished, uint playerId)
    {
        return IsOpen && finished.CharacterId == playerId && finished.Kind == Kind ? Close() : [];
    }

    public IReadOnlyList<IServerCommand> Close()
    {
        if (!IsOpen)
        {
            return [];
        }

        IReadOnlyList<IServerCommand> commands = Stage is BlacksmithStage.ConfirmingCost or BlacksmithStage.Forging
            ? [new AnswerForgeCostCommand(false), new CancelForgeCommand()]
            : [new CancelForgeCommand()];

        IsOpen = false;
        _items = [];
        Cost = 0;
        ForgeTimeLeft = TimeSpan.Zero;

        return commands;
    }

    public bool Put(int slotIndex, int bagSlot, CharacterInventory inventory, ItemTable items)
    {
        if (FindBagItem(bagSlot, inventory, items) is not { } item || !Accepts(slotIndex, item))
        {
            return false;
        }

        for (var index = 0; index < _items.Length; index++)
        {
            if (_items[index]?.BagSlot == bagSlot)
            {
                _items[index] = null;
            }
        }

        _items[slotIndex] = new BlacksmithSlotItem(bagSlot, item.Id);

        return true;
    }

    public bool PutInFreeSlot(int bagSlot, CharacterInventory inventory, ItemTable items)
    {
        if (!IsChoosingItems || UsedBagSlots.Contains(bagSlot))
        {
            return false;
        }

        for (var index = 0; index < _items.Length; index++)
        {
            if (_items[index] == null && Put(index, bagSlot, inventory, items))
            {
                return true;
            }
        }

        return false;
    }

    public bool Take(int slotIndex)
    {
        if (!IsChoosingItems || slotIndex < 0 || slotIndex >= _items.Length || _items[slotIndex] == null)
        {
            return false;
        }

        _items[slotIndex] = null;

        return true;
    }

    private bool IsChoosingItems => IsOpen && Stage == BlacksmithStage.ChoosingItems;

    private int? FindSlotIndex(BlacksmithSlotKind slot)
    {
        var index = ForgeKindDefinition.Of(Kind).SlotKinds.ToList().IndexOf(slot);

        return index >= 0 ? index : null;
    }

    private SubmitForgeItemsCommand BuildSubmitCommand()
    {
        Stage = BlacksmithStage.WaitingForCost;

        return new SubmitForgeItemsCommand(Kind, _items.Select(item => item!.BagSlot).ToArray());
    }

    private static int? FindPliersSocket(int itemId)
    {
        var index = Array.IndexOf(PliersIds, itemId);

        return index >= 0 ? index + 1 : null;
    }

    private static bool Fits(BlacksmithSlotKind slot, ItemEntry item)
    {
        return slot switch
        {
            BlacksmithSlotKind.Equipment => EquipmentTypeIds.Contains(item.TypeId),
            BlacksmithSlotKind.AttributeGem => item.TypeId == AttributeGemTypeId,
            BlacksmithSlotKind.RefiningGem => item.TypeId == RefiningGemTypeId,
            BlacksmithSlotKind.Stabilizer => item.TypeId == StabilizerTypeId,
            BlacksmithSlotKind.Catalyst => item.TypeId == CatalystTypeId,
            BlacksmithSlotKind.CompositionScroll => item.TypeId == CompositionScrollTypeId,
            BlacksmithSlotKind.Gem => item.TypeId is AttributeGemTypeId or RefiningGemTypeId,
            BlacksmithSlotKind.StrengtheningScroll => item.TypeId == StrengtheningScrollTypeId,
            BlacksmithSlotKind.StrengtheningCrystal => item.TypeId == StrengtheningCrystalTypeId,
            BlacksmithSlotKind.UpgradeStone => item.TypeId == UpgradeStoneTypeId,
            BlacksmithSlotKind.Pliers => FindPliersSocket(item.Id) != null,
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
