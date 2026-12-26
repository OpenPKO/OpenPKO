using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Bag;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Storage.Data;
using OpenPKO.Client.Tests.Tools.Debug.ServerPaths;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Guild;

public class VaultTests
{
    private const uint PlayerId = 12;

    private const int BagCapacity = 24;

    private const int AppleId = 3_000;

    private const int SwordId = 289;

    private const int DeedId = 3_988;

    private const long PlayerGold = 3_200_000;

    private const GuildPermissions EachVaultPermission =
        GuildPermissions.ViewVault | GuildPermissions.Deposit | GuildPermissions.Take;

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = AppleId, Name = "Apple", TypeId = 31, MaxStackSize = 99, CanTrade = true },
        new ItemEntry { Id = SwordId, Name = "Short Sword", TypeId = 1, MaxStackSize = 1, CanTrade = true },
        new ItemEntry { Id = DeedId, Name = "Deed", TypeId = 43, MaxStackSize = 1, CanTrade = false },
    ]);

    private GuildMemberList _members;

    private FakeTimeProvider _time;

    private Vault _vault;

    [SetUp]
    public void CreateVault()
    {
        _members = new GuildMemberList();
        _time = new FakeTimeProvider();
        _vault = new Vault(_members, PlayerId, _time);
        JoinGuild(EachVaultPermission);
    }

    [Test]
    public void An_initial_sync_replaces_the_contents_and_another_sync_changes_the_named_slots()
    {
        FillVault(new BagSlot(0, BuildItem(SwordId)), new BagSlot(1, BuildItem(SwordId)));
        FillVault(new BagSlot(4, BuildItem(AppleId, 40)));
        _vault.Change(new VaultChangedEvent(new BagSync(null, [new BagSlot(5, BuildItem(SwordId))])
        {
            Type = BagSyncType.Bank,
        }));

        Assert.That(_vault.Storage.Capacity, Is.EqualTo(48));
        Assert.That(_vault.Storage.UsedSlotCount, Is.EqualTo(2));
        Assert.That(_vault.Storage.Slots[4]?.Count, Is.EqualTo(40));
        Assert.That(_vault.Storage.Slots[5]?.ItemId, Is.EqualTo(SwordId));
    }

    [Test]
    public void A_clear_removes_the_contents_and_the_capacity()
    {
        FillVault(new BagSlot(0, BuildItem(SwordId)));

        _vault.Clear();

        Assert.That(_vault.Storage.Capacity, Is.Zero);
        Assert.That(_vault.Storage.Slots, Is.All.Null);
    }

    [TestCase(GuildPermissions.Speak, false)]
    [TestCase(GuildPermissions.Deposit | GuildPermissions.Take, false)]
    [TestCase(GuildPermissions.ViewVault, true)]
    public void The_permission_to_view_comes_from_the_own_row_of_the_member_list(GuildPermissions permission,
        bool isPermitted)
    {
        JoinGuild(permission);

        Assert.That(_vault.HasViewPermission, Is.EqualTo(isPermitted));
    }

    [Test]
    public void With_no_own_row_in_the_member_list_there_is_no_permission()
    {
        _members.Clear();

        Assert.That(_vault.HasViewPermission, Is.False);
        Assert.That(_vault.HasDepositPermission, Is.False);
        Assert.That(_vault.CanDeposit, Is.False);
        Assert.That(_vault.CanWithdraw, Is.False);
    }

    [Test]
    public void The_own_permission_does_not_depend_on_the_capacity()
    {
        _vault.Change(new VaultChangedEvent(new BagSync(0, [])));

        Assert.That(_vault.HasViewPermission, Is.True);
    }

    [TestCase(GuildPermissions.ViewVault, false, false, false)]
    [TestCase(GuildPermissions.ViewVault | GuildPermissions.Deposit, true, false, false)]
    [TestCase(GuildPermissions.ViewVault | GuildPermissions.Take, false, true, false)]
    [TestCase(EachVaultPermission, true, true, true)]
    [TestCase(GuildPermissions.Deposit | GuildPermissions.Take, false, false, false)]
    public void Each_move_needs_its_permission_and_a_move_inside_the_vault_needs_both(GuildPermissions permission,
        bool isDepositSent, bool isWithdrawalSent, bool isRearrangeSent)
    {
        JoinGuild(permission);
        FillVault(new BagSlot(3, BuildItem(SwordId)));
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId)));

        var deposit = _vault.Deposit(0, 1, null, inventory, Items, out var depositFailure);
        EndWait();
        var withdrawal = _vault.Withdraw(3, 1, null, inventory, Items, out var withdrawalFailure);
        EndWait();
        var rearrange = _vault.Rearrange(3, 4, inventory, out var rearrangeFailure);

        Assert.That(deposit != null, Is.EqualTo(isDepositSent));
        Assert.That(withdrawal != null, Is.EqualTo(isWithdrawalSent));
        Assert.That(rearrange != null, Is.EqualTo(isRearrangeSent));
        Assert.That(new[] { depositFailure, withdrawalFailure, rearrangeFailure }, Is.All.Null);
    }

    [Test]
    public void The_moves_name_both_slots_and_the_count()
    {
        FillVault(new BagSlot(3, BuildItem(AppleId, 40)));
        var inventory = BuildInventory(new BagSlot(0, BuildItem(AppleId, 9)));

        var deposit = _vault.Deposit(0, 5, 7, inventory, Items, out _);
        EndWait();
        var withdrawal = _vault.Withdraw(3, 40, null, inventory, Items, out _);
        EndWait();
        var rearrange = _vault.Rearrange(3, 8, inventory, out _);

        Assert.That(deposit, Is.EqualTo(new MoveVaultItemCommand(
            new StorageMove(StorageSide.Bag, 0, 5, StorageSide.Storage, 7))));
        Assert.That(withdrawal, Is.EqualTo(new MoveVaultItemCommand(
            new StorageMove(StorageSide.Storage, 3, 40, StorageSide.Bag, null))));
        Assert.That(rearrange, Is.EqualTo(new MoveVaultItemCommand(
            new StorageMove(StorageSide.Storage, 3, 0, StorageSide.Storage, 8))));
    }

    [Test]
    public void A_deposit_of_a_locked_item_is_refused_with_its_reason()
    {
        FillVault();
        var locked = BuildItem(SwordId) with { IsLocked = true };

        Assert.That(_vault.Accepts(locked, Items), Is.False);
        Assert.That(_vault.Deposit(0, 1, null, BuildInventory(new BagSlot(0, locked)), Items, out var failure),
            Is.Null);
        Assert.That(failure, Is.EqualTo(VaultMoveFailure.ItemLocked));
    }

    [TestCase(SwordId, false)]
    [TestCase(DeedId, true)]
    public void A_deposit_of_an_item_that_cannot_be_traded_is_refused_with_its_reason(int itemId, bool isTradable)
    {
        FillVault();
        var item = BuildItem(itemId) with { IsTradable = isTradable };

        Assert.That(_vault.Accepts(item, Items), Is.False);
        Assert.That(_vault.Deposit(0, 1, null, BuildInventory(new BagSlot(0, item)), Items, out var failure),
            Is.Null);
        Assert.That(failure, Is.EqualTo(VaultMoveFailure.ItemNotTradable));
    }

    [Test]
    public void A_locked_bag_and_a_target_with_no_room_are_refused_with_their_reasons()
    {
        FillVault(Fill(48));
        var full = BuildInventory(Fill(BagCapacity));

        Assert.That(_vault.Deposit(0, 1, null, full, Items, out var depositFailure), Is.Null);
        Assert.That(_vault.Withdraw(0, 1, null, full, Items, out var withdrawalFailure), Is.Null);

        full.ChangeBagLock(new BagLockReportedEvent(true));

        Assert.That(_vault.Rearrange(0, 1, full, out var lockedFailure), Is.Null);
        Assert.That(depositFailure, Is.EqualTo(VaultMoveFailure.VaultFull));
        Assert.That(withdrawalFailure, Is.EqualTo(VaultMoveFailure.BagFull));
        Assert.That(lockedFailure, Is.EqualTo(VaultMoveFailure.BagLocked));
    }

    [Test]
    public void The_locked_bag_is_the_reason_also_for_a_locked_item()
    {
        FillVault();
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId) with { IsLocked = true }));

        inventory.ChangeBagLock(new BagLockReportedEvent(true));
        _vault.Deposit(0, 1, null, inventory, Items, out var failure);

        Assert.That(failure, Is.EqualTo(VaultMoveFailure.BagLocked));
    }

    [Test]
    public void While_the_client_sorts_the_bag_no_item_moves_and_there_is_no_failure()
    {
        FillVault(new BagSlot(0, BuildItem(AppleId, 40)));
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId)), new BagSlot(1, BuildItem(AppleId, 40)));

        inventory.SortBag(BagSortKey.Name, Items);

        Assert.That(_vault.Deposit(0, 1, null, inventory, Items, out var depositFailure), Is.Null);
        Assert.That(_vault.Withdraw(0, 1, null, inventory, Items, out var withdrawalFailure), Is.Null);
        Assert.That(new[] { depositFailure, withdrawalFailure }, Is.All.Null);
    }

    [Test]
    public void A_refused_move_starts_no_wait()
    {
        FillVault();
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId) with { IsLocked = true }));

        _vault.Deposit(0, 1, null, inventory, Items, out _);

        Assert.That(_vault.WaitLeft, Is.EqualTo(TimeSpan.Zero));
        Assert.That(_vault.CanDeposit, Is.True);
    }

    [Test]
    public void After_a_move_inside_the_vault_each_move_fails_with_the_wait_for_3_seconds()
    {
        FillVault(new BagSlot(3, BuildItem(SwordId)));
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId)));

        Assert.That(_vault.Rearrange(3, 4, inventory, out _), Is.Not.Null);
        Assert.That(_vault.WaitLeft, Is.EqualTo(TimeSpan.FromSeconds(3)));

        _time.Advance(TimeSpan.FromMilliseconds(2_999));

        Assert.That(_vault.WaitLeft, Is.EqualTo(TimeSpan.FromMilliseconds(1)));
        Assert.That(_vault.CanDeposit, Is.False);
        Assert.That(_vault.CanWithdraw, Is.False);
        Assert.That(_vault.HasDepositPermission, Is.True);
        Assert.That(_vault.Deposit(0, 1, null, inventory, Items, out var depositFailure), Is.Null);
        Assert.That(_vault.Withdraw(3, 1, null, inventory, Items, out var withdrawalFailure), Is.Null);
        Assert.That(_vault.Rearrange(3, 4, inventory, out var rearrangeFailure), Is.Null);
        Assert.That(new[] { depositFailure, withdrawalFailure, rearrangeFailure },
            Is.All.EqualTo(VaultMoveFailure.Waiting));

        _time.Advance(TimeSpan.FromMilliseconds(1));

        Assert.That(_vault.WaitLeft, Is.EqualTo(TimeSpan.Zero));
        Assert.That(_vault.Deposit(0, 1, null, inventory, Items, out _), Is.Not.Null);
    }

    [Test]
    public void With_no_permission_a_move_in_the_wait_has_no_failure()
    {
        FillVault(new BagSlot(3, BuildItem(SwordId)));
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId)));

        _vault.Rearrange(3, 4, inventory, out _);
        JoinGuild(GuildPermissions.ViewVault);
        _vault.Deposit(0, 1, null, inventory, Items, out var depositFailure);
        _vault.Withdraw(3, 1, null, inventory, Items, out var withdrawalFailure);
        _vault.Rearrange(3, 4, inventory, out var rearrangeFailure);

        Assert.That(new[] { depositFailure, withdrawalFailure, rearrangeFailure }, Is.All.Null);
    }

    [Test]
    public void The_gold_is_unknown_before_the_first_change_and_after_a_clear()
    {
        Assert.That(_vault.Gold, Is.Null);

        ChangeGold(9_223_372_036_854_775_807);

        Assert.That(_vault.Gold, Is.EqualTo(9_223_372_036_854_775_807));

        _vault.Clear();

        Assert.That(_vault.Gold, Is.Null);
    }

    [TestCase(0L, 0)]
    [TestCase(3_200_000L, 3_200_000)]
    [TestCase(2_000_000_000L, 2_000_000_000)]
    [TestCase(9_000_000_000L, 2_147_483_647)]
    public void The_limit_of_a_gold_deposit_is_the_gold_of_the_player(long playerGold, int limit)
    {
        Assert.That(_vault.FindGoldDepositLimit(playerGold), Is.EqualTo(limit));
    }

    [TestCase(0L, 0L, 0)]
    [TestCase(500L, 0L, 500)]
    [TestCase(9_000_000_000L, 0L, 2_000_000_000)]
    [TestCase(9_000_000_000L, 1_999_999_990L, 10)]
    [TestCase(4L, 1_999_999_990L, 4)]
    [TestCase(9_000_000_000L, 2_000_000_000L, 0)]
    [TestCase(9_000_000_000L, 2_100_000_000L, 0)]
    public void The_limit_of_a_gold_withdrawal_is_the_vault_gold_and_the_room_up_to_2_billion(long vaultGold,
        long playerGold, int limit)
    {
        ChangeGold(vaultGold);

        Assert.That(_vault.FindGoldWithdrawalLimit(playerGold), Is.EqualTo(limit));
    }

    [TestCase(0L, "vault.restriction.no-player-gold")]
    [TestCase(1L, null)]
    public void A_gold_deposit_with_the_limit_0_has_a_reason(long playerGold, string reasonKey)
    {
        Assert.That(_vault.FindGoldDepositRestrictionKey(playerGold), Is.EqualTo(reasonKey));
    }

    [TestCase(0L, 0L, "vault.restriction.no-vault-gold")]
    [TestCase(0L, 2_000_000_000L, "vault.restriction.no-vault-gold")]
    [TestCase(5L, 2_000_000_000L, "vault.restriction.player-gold-full")]
    [TestCase(5L, 1_999_999_999L, null)]
    [TestCase(null, 0L, null)]
    public void A_gold_withdrawal_with_the_limit_0_has_a_reason_and_unknown_gold_is_not_no_gold(long? vaultGold,
        long playerGold, string reasonKey)
    {
        if (vaultGold is { } gold)
        {
            ChangeGold(gold);
        }

        Assert.That(_vault.FindGoldWithdrawalRestrictionKey(playerGold), Is.EqualTo(reasonKey));
    }

    [Test]
    public void With_unknown_gold_a_deposit_goes_out_and_a_withdrawal_does_not()
    {
        Assert.That(_vault.WithdrawGold(1, PlayerGold), Is.Null);
        Assert.That(_vault.DepositGold(1, PlayerGold), Is.EqualTo(new DepositVaultGoldCommand(1)));
    }

    [Test]
    public void A_gold_action_above_its_limit_or_below_1_sends_nothing_and_starts_no_wait()
    {
        ChangeGold(500);

        Assert.That(_vault.DepositGold(3_200_001, PlayerGold), Is.Null);
        Assert.That(_vault.DepositGold(0, PlayerGold), Is.Null);
        Assert.That(_vault.WithdrawGold(501, PlayerGold), Is.Null);
        Assert.That(_vault.WithdrawGold(-1, PlayerGold), Is.Null);
        Assert.That(_vault.WithdrawGold(11, 1_999_999_990), Is.Null);
        Assert.That(_vault.WaitLeft, Is.EqualTo(TimeSpan.Zero));

        Assert.That(_vault.DepositGold(3_200_000, PlayerGold), Is.EqualTo(new DepositVaultGoldCommand(3_200_000)));
        EndWait();
        Assert.That(_vault.WithdrawGold(500, PlayerGold), Is.EqualTo(new WithdrawVaultGoldCommand(500)));
    }

    [TestCase(GuildPermissions.ViewVault, false, false)]
    [TestCase(GuildPermissions.ViewVault | GuildPermissions.Deposit, true, false)]
    [TestCase(GuildPermissions.ViewVault | GuildPermissions.Take, false, true)]
    [TestCase(GuildPermissions.Deposit | GuildPermissions.Take, false, false)]
    public void Each_gold_action_needs_its_permission(GuildPermissions permission, bool isDepositSent,
        bool isWithdrawalSent)
    {
        JoinGuild(permission);
        ChangeGold(500);

        var deposit = _vault.DepositGold(1, PlayerGold);
        EndWait();
        var withdrawal = _vault.WithdrawGold(1, PlayerGold);

        Assert.That(deposit != null, Is.EqualTo(isDepositSent));
        Assert.That(withdrawal != null, Is.EqualTo(isWithdrawalSent));
    }

    [Test]
    public void A_gold_action_and_an_item_move_share_one_wait()
    {
        FillVault(new BagSlot(3, BuildItem(SwordId)));
        ChangeGold(500);
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId)));

        Assert.That(_vault.DepositGold(1, PlayerGold), Is.Not.Null);
        Assert.That(_vault.Deposit(0, 1, null, inventory, Items, out _), Is.Null);
        Assert.That(_vault.Rearrange(3, 4, inventory, out _), Is.Null);
        Assert.That(_vault.WithdrawGold(1, PlayerGold), Is.Null);

        EndWait();

        Assert.That(_vault.Withdraw(3, 1, null, inventory, Items, out _), Is.Not.Null);
        Assert.That(_vault.DepositGold(1, PlayerGold), Is.Null);
        Assert.That(_vault.WithdrawGold(1, PlayerGold), Is.Null);

        EndWait();

        Assert.That(_vault.WithdrawGold(1, PlayerGold), Is.Not.Null);
    }

    private void ChangeGold(long gold)
    {
        _vault.ChangeGold(new VaultGoldChangedEvent(gold));
    }

    private void JoinGuild(GuildPermissions permission)
    {
        _members.ReceivePage(new GuildMemberPageReceivedEvent(0, new GuildHeader(5, "Crew", 4),
        [
            new GuildMember(4, "Anne", "Cleric", 30, true, EachVaultPermission),
            new GuildMember(PlayerId, "T1", "Champion", 40, true, permission),
        ], true));
    }

    private void EndWait()
    {
        _time.Advance(TimeSpan.FromSeconds(3));
    }

    private void FillVault(params BagSlot[] slots)
    {
        _vault.Change(new VaultChangedEvent(new BagSync(48, slots)));
    }

    private static BagSlot[] Fill(int count)
    {
        return Enumerable.Range(0, count).Select(slot => new BagSlot(slot, BuildItem(SwordId))).ToArray();
    }

    private static CharacterInventory BuildInventory(params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "T1");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player,
            new BagSync(BagCapacity, slots), false, new BagItem?[CharacterInventory.EquipmentSlotCount], [],
            player.WorldId));
    }

    private static BagItem BuildItem(int itemId, int count = 1)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }
}
