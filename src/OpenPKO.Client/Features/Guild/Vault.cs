using System;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Storage.Data;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Guild;

public class Vault : IStorageAccess
{
    public static readonly TimeSpan WaitLength = TimeSpan.FromSeconds(3);

    private const long CharacterGoldLimit = 2_000_000_000;

    private readonly GuildMemberList _members;

    private readonly uint _playerId;

    private readonly TimeProvider _timeProvider;

    private long? _waitStart;

    public Vault(GuildMemberList members, uint playerId, TimeProvider timeProvider)
    {
        _members = members;
        _playerId = playerId;
        _timeProvider = timeProvider;
        Log = new VaultLog(members, playerId, timeProvider);
    }

    public ItemStorage Storage { get; } = new();

    public VaultLog Log { get; }

    public long? Gold { get; private set; }

    public bool HasViewPermission => _members.HasPermission(_playerId, GuildPermissions.ViewVault);

    public bool HasDepositPermission =>
        HasViewPermission && _members.HasPermission(_playerId, GuildPermissions.Deposit);

    public bool HasTakePermission => HasViewPermission && _members.HasPermission(_playerId, GuildPermissions.Take);

    public bool CanDeposit => HasDepositPermission && !IsWaiting;

    public bool CanWithdraw => HasTakePermission && !IsWaiting;

    public TimeSpan WaitLeft
    {
        get
        {
            if (_waitStart is not { } start)
            {
                return TimeSpan.Zero;
            }

            var left = WaitLength - _timeProvider.GetElapsedTime(start);

            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    private bool IsWaiting => WaitLeft > TimeSpan.Zero;

    public void Change(VaultChangedEvent changed)
    {
        Storage.Change(changed.Sync);
    }

    public void ChangeGold(VaultGoldChangedEvent changed)
    {
        Gold = changed.Gold;
    }

    public void Clear()
    {
        Storage.Clear();
        Gold = null;
        Log.Clear();
    }

    public int FindGoldDepositLimit(long playerGold)
    {
        return (int)Math.Clamp(playerGold, 0, int.MaxValue);
    }

    public int FindGoldWithdrawalLimit(long playerGold)
    {
        return (int)Math.Clamp(CharacterGoldLimit - playerGold, 0, Math.Min(Gold ?? 0, CharacterGoldLimit));
    }

    public string? FindGoldDepositRestrictionKey(long playerGold)
    {
        return FindGoldDepositLimit(playerGold) == 0 ? "vault.restriction.no-player-gold" : null;
    }

    public string? FindGoldWithdrawalRestrictionKey(long playerGold)
    {
        if (Gold == 0)
        {
            return "vault.restriction.no-vault-gold";
        }

        return playerGold >= CharacterGoldLimit ? "vault.restriction.player-gold-full" : null;
    }

    public DepositVaultGoldCommand? DepositGold(int gold, long playerGold)
    {
        if (!CanDeposit || gold < 1 || gold > FindGoldDepositLimit(playerGold))
        {
            return null;
        }

        StartWait();

        return new DepositVaultGoldCommand(gold);
    }

    public WithdrawVaultGoldCommand? WithdrawGold(int gold, long playerGold)
    {
        if (!CanWithdraw || gold < 1 || gold > FindGoldWithdrawalLimit(playerGold))
        {
            return null;
        }

        StartWait();

        return new WithdrawVaultGoldCommand(gold);
    }

    public bool Accepts(BagItem item, ItemTable items)
    {
        return FindItemFailure(item, items) == null;
    }

    public MoveVaultItemCommand? Deposit(int bagSlot, int count, int? slot, CharacterInventory inventory,
        ItemTable items, out VaultMoveFailure? failure)
    {
        failure = null;

        if (!CanDeposit)
        {
            failure = HasDepositPermission ? VaultMoveFailure.Waiting : null;

            return null;
        }

        if (inventory.CanMoveBagItemFrom(bagSlot))
        {
            failure = FindItemFailure(inventory.Bag[bagSlot]!, items);
        }

        if (failure != null)
        {
            return null;
        }

        var move = Storage.Deposit(bagSlot, count, slot, inventory, items, out var storageFailure);

        failure = ToVaultFailure(storageFailure);

        return Start(move);
    }

    public MoveVaultItemCommand? Withdraw(int slot, int count, int? bagSlot, CharacterInventory inventory,
        ItemTable items, out VaultMoveFailure? failure)
    {
        failure = null;

        if (!CanWithdraw)
        {
            failure = HasTakePermission ? VaultMoveFailure.Waiting : null;

            return null;
        }

        var move = Storage.Withdraw(slot, count, bagSlot, inventory, items, out var storageFailure);

        failure = ToVaultFailure(storageFailure);

        return Start(move);
    }

    public MoveVaultItemCommand? Rearrange(int source, int destination, CharacterInventory inventory,
        out VaultMoveFailure? failure)
    {
        failure = null;

        if (!CanWithdraw || !CanDeposit)
        {
            failure = HasTakePermission && HasDepositPermission ? VaultMoveFailure.Waiting : null;

            return null;
        }

        var move = Storage.Rearrange(source, destination, inventory, out var storageFailure);

        failure = ToVaultFailure(storageFailure);

        return Start(move);
    }

    private MoveVaultItemCommand? Start(StorageMove? move)
    {
        if (move == null)
        {
            return null;
        }

        StartWait();

        return new MoveVaultItemCommand(move);
    }

    private void StartWait()
    {
        _waitStart = _timeProvider.GetTimestamp();
    }

    private static VaultMoveFailure? FindItemFailure(BagItem item, ItemTable items)
    {
        if (item.IsLocked)
        {
            return VaultMoveFailure.ItemLocked;
        }

        return items.TryGetById(item.ItemId, out var entry)
               && ItemTooltipMapper.RestrictionsOf(entry, item).HasFlag(ItemRestrictions.Trade)
            ? VaultMoveFailure.ItemNotTradable
            : null;
    }

    private static VaultMoveFailure? ToVaultFailure(StorageMoveFailure? failure)
    {
        return failure switch
        {
            null => null,
            StorageMoveFailure.BagLocked => VaultMoveFailure.BagLocked,
            StorageMoveFailure.BagFull => VaultMoveFailure.BagFull,
            _ => VaultMoveFailure.VaultFull,
        };
    }
}
