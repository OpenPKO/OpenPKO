using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Blacksmith;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Forge.Commands;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Forge.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Blacksmith;

public class BlacksmithSessionTests
{
    private const uint PlayerId = 12;

    private const uint NpcId = 42;

    private const int BagCapacity = 8;

    private const int SwordId = 1;

    private const int RageGemId = 860;

    private const int RefiningGemId = 885;

    private const int PotionId = 3_143;

    private const int CompositionScrollId = 3_885;

    private const int StrengtheningScrollId = 455;

    private const int StrengtheningCrystalId = 456;

    private const int SoulOfKylinId = 2_403;

    private static readonly int TwoGemsForge = unchecked((int)3_053_021_000u);

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = SoulOfKylinId, Name = "Soul of Kylin", TypeId = 41 },
        new ItemEntry { Id = BlacksmithSession.FirstSocketPliersId, Name = "1st Slot Blacksmith's Plier", TypeId = 41 },
        new ItemEntry { Id = BlacksmithSession.SecondSocketPliersId, Name = "2nd Slot Blacksmith's Plier", TypeId = 41 },
        new ItemEntry { Id = BlacksmithSession.ThirdSocketPliersId, Name = "3rd Slot Blacksmith's Plier", TypeId = 41 },
        new ItemEntry { Id = StrengtheningScrollId, Name = "Strengthening Scroll", TypeId = 62 },
        new ItemEntry { Id = StrengtheningCrystalId, Name = "Strengthening Crystal", TypeId = 63 },
        new ItemEntry { Id = SwordId, Name = "Sturdy Cutlass", TypeId = 1 },
        new ItemEntry { Id = RageGemId, Name = "Gem of Rage", TypeId = 49 },
        new ItemEntry { Id = RefiningGemId, Name = "Refining Gem", TypeId = 50 },
        new ItemEntry { Id = PotionId, Name = "Elixir", TypeId = 31 },
        new ItemEntry { Id = CompositionScrollId, Name = "Gem Composition Scroll", TypeId = 47 },
    ]);

    [Test]
    public void An_opened_forge_window_has_an_equipment_an_attribute_gem_and_a_refining_gem_slot_and_no_items()
    {
        var session = Open(ForgeKind.Forge);

        Assert.That(session.IsOpen, Is.True);
        Assert.That(session.Kind, Is.EqualTo(ForgeKind.Forge));
        Assert.That(session.NpcId, Is.EqualTo(NpcId));
        Assert.That(session.Slots.Select(slot => slot.Kind), Is.EqualTo(new[]
        {
            BlacksmithSlotKind.Equipment, BlacksmithSlotKind.AttributeGem, BlacksmithSlotKind.RefiningGem,
        }));
        Assert.That(session.Slots.Select(slot => slot.Item), Is.All.Null);
        Assert.That(session.HasAllItems, Is.False);
    }

    [Test]
    public void A_slot_takes_a_bag_item_of_its_item_type()
    {
        var session = Open(ForgeKind.Forge);
        var inventory = BuildInventory(new BagSlot(3, BuildItem(RageGemId)));

        Assert.That(session.Put(1, 3, inventory, Items), Is.True);
        Assert.That(session.Slots[1].Item, Is.EqualTo(new BlacksmithSlotItem(3, RageGemId)));
    }

    [Test]
    public void A_slot_rejects_a_bag_item_of_another_item_type()
    {
        var session = Open(ForgeKind.Forge);
        var inventory = BuildInventory(new BagSlot(3, BuildItem(RageGemId)));

        Assert.That(session.Put(2, 3, inventory, Items), Is.False);
        Assert.That(session.Put(0, 3, inventory, Items), Is.False);
        Assert.That(session.Slots.Select(slot => slot.Item), Is.All.Null);
    }

    [Test]
    public void A_slot_rejects_an_empty_bag_slot()
    {
        var session = Open(ForgeKind.Forge);

        Assert.That(session.Put(1, 3, BuildInventory(), Items), Is.False);
    }

    [Test]
    public void The_slots_take_the_items_in_any_order_and_the_window_is_ready_when_each_slot_has_an_item()
    {
        var session = Open(ForgeKind.Forge);
        var inventory = ForgeInventory();

        session.Put(2, 5, inventory, Items);
        session.Put(1, 4, inventory, Items);

        Assert.That(session.HasAllItems, Is.False);

        session.Put(0, 0, inventory, Items);

        Assert.That(session.HasAllItems, Is.True);
        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[] { 0, 4, 5 }));
    }

    [Test]
    public void A_put_on_a_slot_that_has_an_item_puts_the_old_item_back_in_the_bag()
    {
        var session = Open(ForgeKind.Forge);
        var inventory = BuildInventory(new BagSlot(4, BuildItem(RageGemId)), new BagSlot(6, BuildItem(RageGemId)));

        session.Put(1, 4, inventory, Items);
        session.Put(1, 6, inventory, Items);

        Assert.That(session.Slots[1].Item, Is.EqualTo(new BlacksmithSlotItem(6, RageGemId)));
        Assert.That(session.UsedBagSlots, Is.EqualTo(new[] { 6 }));
    }

    [Test]
    public void A_bag_item_put_on_a_second_slot_leaves_its_first_slot()
    {
        var session = Open(ForgeKind.Combine);
        var inventory = BuildInventory(new BagSlot(4, BuildItem(RageGemId, 2)));

        session.Put(1, 4, inventory, Items);
        session.Put(2, 4, inventory, Items);

        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[] { null, null, 4 }));
    }

    [Test]
    public void A_take_empties_the_slot()
    {
        var session = Open(ForgeKind.Forge);
        var inventory = ForgeInventory();
        session.Put(1, 4, inventory, Items);

        Assert.That(session.Take(1), Is.True);
        Assert.That(session.Slots[1].Item, Is.Null);
        Assert.That(session.Take(1), Is.False);
    }

    [Test]
    public void A_quick_put_goes_into_the_first_free_slot_that_takes_the_item()
    {
        var session = Open(ForgeKind.Combine);
        var inventory = BuildInventory(new BagSlot(4, BuildItem(RageGemId)), new BagSlot(6, BuildItem(RageGemId)));

        Assert.That(session.PutInFreeSlot(4, inventory, Items), Is.True);
        Assert.That(session.PutInFreeSlot(6, inventory, Items), Is.True);
        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[] { null, 4, 6 }));
    }

    [Test]
    public void A_quick_put_with_no_free_slot_that_takes_the_item_puts_nothing()
    {
        var session = Open(ForgeKind.Forge);
        var inventory = BuildInventory(new BagSlot(4, BuildItem(RageGemId)), new BagSlot(6, BuildItem(RageGemId)),
            new BagSlot(7, BuildItem(PotionId)));
        session.Put(1, 4, inventory, Items);

        Assert.That(session.PutInFreeSlot(6, inventory, Items), Is.False);
        Assert.That(session.PutInFreeSlot(7, inventory, Items), Is.False);
        Assert.That(session.Slots[1].Item?.BagSlot, Is.EqualTo(4));
    }

    [Test]
    public void A_quick_put_of_a_bag_item_that_is_in_a_slot_puts_nothing()
    {
        var session = Open(ForgeKind.Combine);
        var inventory = BuildInventory(new BagSlot(4, BuildItem(RageGemId, 2)));
        session.Put(1, 4, inventory, Items);

        Assert.That(session.PutInFreeSlot(4, inventory, Items), Is.False);
        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[] { null, 4, null }));
    }

    [Test]
    public void The_action_asks_the_server_with_the_bag_slots_in_the_order_of_the_slots()
    {
        var session = OpenReadyForge();

        var commands = session.Submit(ForgeInventory());

        var ask = (SubmitForgeItemsCommand)commands.Single();
        Assert.That(ask.Kind, Is.EqualTo(ForgeKind.Forge));
        Assert.That(ask.BagSlots, Is.EqualTo(new[] { 0, 4, 5 }));
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.WaitingForCost));
    }

    [Test]
    public void The_action_sends_nothing_until_each_slot_has_an_item()
    {
        var session = Open(ForgeKind.Forge);
        var inventory = ForgeInventory();
        session.Put(0, 0, inventory, Items);

        Assert.That(session.CanSubmit(inventory), Is.False);
        Assert.That(session.Submit(inventory), Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.ChoosingItems));
    }

    [Test]
    public void The_slots_do_not_change_while_the_ask_waits_for_the_server()
    {
        var session = OpenReadyForge();
        var inventory = ForgeInventory();
        session.Submit(inventory);

        Assert.That(session.Take(1), Is.False);
        Assert.That(session.Put(1, 4, inventory, Items), Is.False);
        Assert.That(session.HasAllItems, Is.True);
    }

    [Test]
    public void The_combine_action_opens_the_client_confirm_and_sends_nothing()
    {
        var session = OpenReadyCombine();

        Assert.That(session.Submit(CombineInventory()), Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.ConfirmingCombine));
    }

    [Test]
    public void Yes_on_the_combine_confirm_sends_the_ask()
    {
        var session = OpenReadyCombine();
        session.Submit(CombineInventory());

        var ask = (SubmitForgeItemsCommand)session.ConfirmCombine().Single();

        Assert.That(ask.Kind, Is.EqualTo(ForgeKind.Combine));
        Assert.That(ask.BagSlots, Is.EqualTo(new[] { 2, 4, 6 }));
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.WaitingForCost));
    }

    [Test]
    public void No_on_the_combine_confirm_keeps_the_window_and_its_items()
    {
        var session = OpenReadyCombine();
        session.Submit(CombineInventory());

        session.CancelCombine();

        Assert.That(session.IsOpen, Is.True);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.ChoosingItems));
        Assert.That(session.HasAllItems, Is.True);
    }

    [Test]
    public void Yes_on_the_combine_confirm_after_a_bag_sync_took_an_item_sends_nothing_and_goes_back_to_the_items()
    {
        var session = OpenReadyCombine();
        session.Submit(CombineInventory());
        session.ClearChangedItems(BuildInventory(new BagSlot(2, BuildItem(CompositionScrollId)),
            new BagSlot(4, BuildItem(RageGemId))));

        Assert.That(session.ConfirmCombine(), Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.ChoosingItems));
    }

    [Test]
    public void The_combine_confirm_is_only_for_the_combine_window()
    {
        var session = OpenReadyForge();
        session.Submit(ForgeInventory());

        Assert.That(session.ConfirmCombine(), Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.WaitingForCost));
    }

    [Test]
    public void A_cost_from_the_server_opens_the_cost_confirm_with_its_cost()
    {
        var session = OpenReadyForge();
        session.Submit(ForgeInventory());

        Assert.That(session.ReceiveCost(new ForgeCostAskedEvent(ForgeKind.Forge, 500_000)), Is.True);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.ConfirmingCost));
        Assert.That(session.Cost, Is.EqualTo(500_000));
    }

    [Test]
    public void A_cost_before_the_ask_or_for_another_kind_is_ignored()
    {
        var session = OpenReadyForge();

        Assert.That(session.ReceiveCost(new ForgeCostAskedEvent(ForgeKind.Forge, 500_000)), Is.False);

        session.Submit(ForgeInventory());

        Assert.That(session.ReceiveCost(new ForgeCostAskedEvent(ForgeKind.Socket, 100_000)), Is.False);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.WaitingForCost));
    }

    [Test]
    public void Yes_on_the_cost_confirm_sends_the_answer_yes()
    {
        var session = OpenReadyEffectiveness();
        session.Submit(EffectivenessInventory());
        session.ReceiveCost(new ForgeCostAskedEvent(ForgeKind.Effectiveness, 90_000));

        Assert.That(session.AcceptCost(), Is.EqualTo(new[] { new AnswerForgeCostCommand(true) }));
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.WaitingForResult));
    }

    [Test]
    public void Yes_on_the_forge_cost_confirm_starts_the_forge_progress_and_sends_nothing()
    {
        var session = AskForgeCost();

        Assert.That(session.AcceptCost(), Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.Forging));
        Assert.That(session.ForgeTimeLeft, Is.EqualTo(TimeSpan.FromSeconds(10)));
    }

    [Test]
    public void The_forge_progress_sends_the_answer_yes_at_its_end()
    {
        var session = AskForgeCost();
        session.AcceptCost();

        Assert.That(session.TickForging(TimeSpan.FromSeconds(6)), Is.Empty);
        Assert.That(session.ForgeTimeLeft, Is.EqualTo(TimeSpan.FromSeconds(4)));
        Assert.That(session.TickForging(TimeSpan.FromSeconds(4)),
            Is.EqualTo(new[] { new AnswerForgeCostCommand(true) }));
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.WaitingForResult));
        Assert.That(session.TickForging(TimeSpan.FromSeconds(1)), Is.Empty);
    }

    [Test]
    public void No_on_the_cost_confirm_sends_the_answer_no_then_the_cancel_and_closes_the_window()
    {
        var session = AskForgeCost();

        Assert.That(session.DeclineCost(),
            Is.EqualTo(new IServerCommand[] { new AnswerForgeCostCommand(false), new CancelForgeCommand() }));
        Assert.That(session.IsOpen, Is.False);
        Assert.That(session.Slots, Is.Empty);
    }

    [Test]
    public void A_close_sends_the_cancel_and_empties_the_window()
    {
        var session = OpenReadyForge();

        Assert.That(session.Close(), Is.EqualTo(new[] { new CancelForgeCommand() }));
        Assert.That(session.IsOpen, Is.False);
        Assert.That(session.Slots, Is.Empty);
        Assert.That(session.UsedBagSlots, Is.Empty);
    }

    [Test]
    public void A_close_while_the_cost_confirm_is_open_sends_the_answer_no_then_the_cancel()
    {
        var session = AskForgeCost();

        Assert.That(session.Close(),
            Is.EqualTo(new IServerCommand[] { new AnswerForgeCostCommand(false), new CancelForgeCommand() }));
    }

    [Test]
    public void A_close_during_the_forge_progress_sends_the_answer_no_then_the_cancel()
    {
        var session = AskForgeCost();
        session.AcceptCost();
        session.TickForging(TimeSpan.FromSeconds(3));

        Assert.That(session.Close(),
            Is.EqualTo(new IServerCommand[] { new AnswerForgeCostCommand(false), new CancelForgeCommand() }));
        Assert.That(session.TickForging(TimeSpan.FromSeconds(10)), Is.Empty);
    }

    [Test]
    public void A_close_while_the_combine_confirm_is_open_sends_only_the_cancel()
    {
        var session = OpenReadyCombine();
        session.Submit(CombineInventory());

        Assert.That(session.Close(), Is.EqualTo(new[] { new CancelForgeCommand() }));
    }

    [Test]
    public void A_close_after_the_answer_sends_only_the_cancel()
    {
        var session = OpenReadyEffectiveness();
        session.Submit(EffectivenessInventory());
        session.ReceiveCost(new ForgeCostAskedEvent(ForgeKind.Effectiveness, 90_000));
        session.AcceptCost();

        Assert.That(session.Close(), Is.EqualTo(new[] { new CancelForgeCommand() }));
    }

    [Test]
    public void A_closed_window_sends_nothing_on_a_second_close()
    {
        var session = OpenReadyForge();
        session.Close();

        Assert.That(session.Close(), Is.Empty);
    }

    [Test]
    public void Gem_extraction_with_pliers_of_a_socket_with_a_gem_and_a_free_bag_slot_can_submit()
    {
        var inventory = ExtractionInventory(BlacksmithSession.FirstSocketPliersId, TwoGemsForge);
        var session = OpenReadyExtraction(inventory);

        Assert.That(session.FindActionBlock(inventory), Is.EqualTo(BlacksmithActionBlock.None));
        Assert.That(session.PliersSocketNumber, Is.EqualTo(1));
        Assert.That(session.CanSubmit(inventory), Is.True);
    }

    [Test]
    public void Gem_extraction_with_pliers_of_a_socket_with_no_gem_cannot_submit()
    {
        var inventory = ExtractionInventory(BlacksmithSession.ThirdSocketPliersId, TwoGemsForge);
        var session = OpenReadyExtraction(inventory);

        Assert.That(session.FindActionBlock(inventory), Is.EqualTo(BlacksmithActionBlock.EmptyPliersSocket));
        Assert.That(session.PliersSocketNumber, Is.EqualTo(3));
        Assert.That(session.CanSubmit(inventory), Is.False);
        Assert.That(session.Submit(inventory), Is.Empty);
    }

    [Test]
    public void Gem_extraction_with_a_full_bag_cannot_submit()
    {
        var inventory = ExtractionInventory(BlacksmithSession.SecondSocketPliersId, TwoGemsForge,
            Enumerable.Range(2, BagCapacity - 2).Select(slot => new BagSlot(slot, BuildItem(PotionId))).ToArray());
        var session = OpenReadyExtraction(inventory);

        Assert.That(session.FindActionBlock(inventory), Is.EqualTo(BlacksmithActionBlock.BagFull));
        Assert.That(session.CanSubmit(inventory), Is.False);
    }

    [Test]
    public void The_gem_extraction_block_waits_until_each_slot_has_an_item()
    {
        var inventory = ExtractionInventory(BlacksmithSession.ThirdSocketPliersId, TwoGemsForge);
        var session = Open(ForgeKind.GemExtraction);
        session.Put(1, 1, inventory, Items);

        Assert.That(session.FindActionBlock(inventory), Is.EqualTo(BlacksmithActionBlock.None));
    }

    [Test]
    public void The_pliers_slot_takes_only_the_blacksmith_pliers()
    {
        var session = Open(ForgeKind.GemExtraction);
        var inventory = BuildInventory(new BagSlot(1, BuildItem(BlacksmithSession.SecondSocketPliersId)),
            new BagSlot(2, BuildItem(SoulOfKylinId)));

        Assert.That(session.Put(1, 2, inventory, Items), Is.False);
        Assert.That(session.Put(1, 1, inventory, Items), Is.True);
    }

    [Test]
    public void A_bag_sync_clears_a_slot_whose_bag_slot_no_longer_holds_its_item()
    {
        var session = OpenReadyForge();
        var synced = BuildInventory(new BagSlot(0, BuildItem(SwordId)), new BagSlot(4, BuildItem(RefiningGemId)),
            new BagSlot(5, BuildItem(RefiningGemId)));

        session.ClearChangedItems(synced);

        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[] { 0, null, 5 }));
        Assert.That(session.HasAllItems, Is.False);
    }

    [Test]
    public void A_bag_sync_clears_a_slot_whose_bag_slot_is_empty()
    {
        var session = OpenReadyForge();

        session.ClearChangedItems(BuildInventory(new BagSlot(4, BuildItem(RageGemId)),
            new BagSlot(5, BuildItem(RefiningGemId))));

        Assert.That(session.Slots[0].Item, Is.Null);
    }

    [Test]
    public void A_rejection_of_the_ask_keeps_the_window_open_so_that_the_player_can_change_the_items()
    {
        var session = OpenReadyForge();
        session.Submit(ForgeInventory());

        Assert.That(session.ReceiveRejection(new ForgeRejectedEvent(ForgeKind.Forge)), Is.True);
        Assert.That(session.IsOpen, Is.True);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.ChoosingItems));
        Assert.That(session.Take(1), Is.True);
    }

    [Test]
    public void A_rejection_of_another_kind_or_with_no_ask_is_ignored()
    {
        var session = OpenReadyForge();

        Assert.That(session.ReceiveRejection(new ForgeRejectedEvent(ForgeKind.Forge)), Is.False);

        session.Submit(ForgeInventory());

        Assert.That(session.ReceiveRejection(new ForgeRejectedEvent(ForgeKind.Combine)), Is.False);
        Assert.That(session.Stage, Is.EqualTo(BlacksmithStage.WaitingForCost));
    }

    [Test]
    public void The_result_for_the_player_closes_the_window_with_the_cancel()
    {
        var session = AskForgeCost();
        session.AcceptCost();
        session.TickForging(BlacksmithSession.ForgeDuration);

        var commands = session.ReceiveResult(
            new ForgeFinishedEvent(PlayerId, ForgeKind.Forge, ForgeOutcome.Success), PlayerId);

        Assert.That(commands, Is.EqualTo(new[] { new CancelForgeCommand() }));
        Assert.That(session.IsOpen, Is.False);
    }

    [Test]
    public void The_result_for_another_character_or_another_kind_keeps_the_window()
    {
        var session = OpenReadyForge();
        session.Submit(ForgeInventory());

        Assert.That(session.ReceiveResult(
            new ForgeFinishedEvent(PlayerId + 1, ForgeKind.Forge, ForgeOutcome.Failure), PlayerId),
            Is.Empty);
        Assert.That(session.ReceiveResult(
            new ForgeFinishedEvent(PlayerId, ForgeKind.Socket, ForgeOutcome.Success), PlayerId),
            Is.Empty);
        Assert.That(session.IsOpen, Is.True);
    }

    private static BlacksmithSession OpenReadyExtraction(CharacterInventory inventory)
    {
        var session = Open(ForgeKind.GemExtraction);

        session.Put(0, 0, inventory, Items);
        session.Put(1, 1, inventory, Items);

        return session;
    }

    private static CharacterInventory ExtractionInventory(int pliersId, int forgeParameter, params BagSlot[] more)
    {
        return BuildInventory(more.Prepend(new BagSlot(1, BuildItem(pliersId)))
            .Prepend(new BagSlot(0, BuildItem(SwordId, forgeParameter: forgeParameter))).ToArray());
    }

    private static BlacksmithSession AskForgeCost()
    {
        var session = OpenReadyForge();

        session.Submit(ForgeInventory());
        session.ReceiveCost(new ForgeCostAskedEvent(ForgeKind.Forge, 500_000));

        return session;
    }

    private static BlacksmithSession OpenReadyEffectiveness()
    {
        var session = Open(ForgeKind.Effectiveness);
        var inventory = EffectivenessInventory();

        session.Put(0, 1, inventory, Items);
        session.Put(1, 0, inventory, Items);
        session.Put(2, 3, inventory, Items);

        return session;
    }

    private static CharacterInventory EffectivenessInventory()
    {
        return BuildInventory(new BagSlot(0, BuildItem(SwordId)), new BagSlot(1, BuildItem(StrengtheningScrollId)),
            new BagSlot(3, BuildItem(StrengtheningCrystalId)));
    }

    private static BlacksmithSession OpenReadyForge()
    {
        var session = Open(ForgeKind.Forge);
        var inventory = ForgeInventory();

        session.Put(0, 0, inventory, Items);
        session.Put(1, 4, inventory, Items);
        session.Put(2, 5, inventory, Items);

        return session;
    }

    private static BlacksmithSession OpenReadyCombine()
    {
        var session = Open(ForgeKind.Combine);
        var inventory = CombineInventory();

        session.Put(0, 2, inventory, Items);
        session.Put(1, 4, inventory, Items);
        session.Put(2, 6, inventory, Items);

        return session;
    }

    private static CharacterInventory CombineInventory()
    {
        return BuildInventory(new BagSlot(2, BuildItem(CompositionScrollId)), new BagSlot(4, BuildItem(RageGemId)),
            new BagSlot(6, BuildItem(RageGemId)));
    }

    private static CharacterInventory ForgeInventory()
    {
        return BuildInventory(new BagSlot(0, BuildItem(SwordId)), new BagSlot(4, BuildItem(RageGemId)),
            new BagSlot(5, BuildItem(RefiningGemId)));
    }

    private static BlacksmithSession Open(ForgeKind kind)
    {
        var session = new BlacksmithSession();

        session.Open(kind, NpcId);

        return session;
    }

    private static CharacterInventory BuildInventory(params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "Player", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "Player");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player,
            new BagSync(BagCapacity, slots), false, new BagItem?[CharacterInventory.EquipmentSlotCount], [],
            player.WorldId));
    }

    private static BagItem BuildItem(int itemId, int count = 1, int forgeParameter = 0)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, forgeParameter, 0,
            new Dictionary<CharacterStat, float>());
    }
}
