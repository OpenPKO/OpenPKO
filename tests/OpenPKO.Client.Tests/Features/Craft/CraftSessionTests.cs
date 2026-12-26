using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Craft;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Craft;

public class CraftSessionTests
{
    private const uint PlayerId = 12;

    private const uint NpcId = 2_952_796_583;

    private const int BagCapacity = 24;

    private const int FairyId = 183;

    private const int ManufacturingBlueprintId = 2_300;

    private const int CookingBlueprintId = 2_302;

    private const int SealedBlueprintId = 1_000;

    private const int BlackHoleCrystalId = 1_068;

    private const int CrystalCauldronId = 1_067;

    private const int GoatHornId = 4_423;

    private const int AshWoodStripId = 3_999;

    private const int ElvenFruitId = 3_116;

    private const int ShipFlamerId = 1_143;

    private const int FairyCoinId = 855;

    private const int FairySlot = 0;

    private const int BlueprintSlot = 1;

    private const int ToolSlot = 2;

    private const int FirstMaterialSlot = 3;

    private const int SecondMaterialSlot = 4;

    private const int ThirdMaterialSlot = 5;

    private const int FairyBag = 0;

    private const int BlueprintBag = 1;

    private const int ToolBag = 2;

    private const int GoatHornBag = 3;

    private const int AshWoodStripBag = 4;

    private const int ElvenFruitBag = 5;

    private const int CookingBlueprintBag = 6;

    private const int CrystalCauldronBag = 7;

    private const int SealedBlueprintBag = 8;

    private const int FairyCoinBag = 9;

    private const int SecondGoatHornBag = 10;

    private const int ManufacturingBlueprintBag = 11;

    private const int CraftingBlueprintBag = 12;

    private const int BlackHoleCrystalBag = 13;

    private const int AntiMatterCrystalBag = 14;

    private const int ParticleCrystalBag = 15;

    private const int CraftingBlueprintId = 2_301;

    private const int AntiMatterCrystalId = 1_069;

    private const int ParticleCrystalId = 1_070;

    private const int AnalyzeFairySlot = 0;

    private const int AnalyzeToolSlot = 1;

    private const int EquipmentSlot = 2;

    private const int CatalystSlot = 3;

    private const int EquipmentBag = 16;

    private const int CatalystBag = 17;

    private const int SwordId = 1;

    private const int SwordTypeId = 1;

    private const int CatalystId = 2_625;

    private static readonly ItemEntry Sword = new() { Id = SwordId, Name = "Short Sword", TypeId = SwordTypeId };

    private const int BetSampleCount = 64;

    private static readonly TimeSpan RunTime = TimeSpan.FromSeconds(10);

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = FairyId, Name = "Fairy of Life", TypeId = 59 },
        new ItemEntry { Id = ManufacturingBlueprintId, Name = "Manufacturing Blueprint", TypeId = 69 },
        new ItemEntry { Id = CookingBlueprintId, Name = "Cooking Blueprint", TypeId = 69 },
        new ItemEntry { Id = SealedBlueprintId, Name = "Blurry Blueprint", TypeId = 31 },
        new ItemEntry { Id = BlackHoleCrystalId, Name = "Black Hole Crystal", TypeId = 70 },
        new ItemEntry { Id = CrystalCauldronId, Name = "Crystal Cauldron", TypeId = 70 },
        new ItemEntry { Id = GoatHornId, Name = "Pointed Goat Horn", TypeId = 41 },
        new ItemEntry { Id = AshWoodStripId, Name = "Ash Wood Strip", TypeId = 41 },
        new ItemEntry { Id = ElvenFruitId, Name = "Elven Fruit", TypeId = 31 },
        new ItemEntry { Id = ShipFlamerId, Name = "Ship Flamer Lv1", TypeId = 71 },
        new ItemEntry { Id = FairyCoinId, Name = "Fairy Coin", TypeId = 41 },
        new ItemEntry { Id = CraftingBlueprintId, Name = "Crafting Blueprint", TypeId = 69 },
        new ItemEntry { Id = AntiMatterCrystalId, Name = "Anti Matter Crystal", TypeId = 70 },
        new ItemEntry { Id = ParticleCrystalId, Name = "Particle Crystal", TypeId = 70 },
        new ItemEntry { Id = CatalystId, Name = "Catalyst", TypeId = 41 },
        Sword,
    ]);

    [Test]
    public void An_opened_manufacturing_window_has_a_fairy_a_blueprint_a_tool_and_three_material_slots()
    {
        var session = Open();

        Assert.That(session.IsOpen, Is.True);
        Assert.That(session.Skill, Is.EqualTo(CraftSkill.Manufacturing));
        Assert.That(session.NpcId, Is.EqualTo(NpcId));
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
        Assert.That(session.Slots.Select(slot => slot.Kind), Is.EqualTo(new[]
        {
            CraftSlotKind.Fairy, CraftSlotKind.Blueprint, CraftSlotKind.Tool, CraftSlotKind.Material,
            CraftSlotKind.Material, CraftSlotKind.Material,
        }));
        Assert.That(session.Slots.Select(slot => slot.Item), Is.All.Null);
        Assert.That(session.RepeatCount, Is.EqualTo(1));
        Assert.That(session.Result, Is.Null);
    }

    [TestCase(CraftSkill.Cooking)]
    [TestCase(CraftSkill.Crafting)]
    public void A_cooking_or_crafting_window_has_the_slots_of_the_manufacturing_window_and_no_repeat_count(
        CraftSkill skill)
    {
        var session = new CraftSession();

        Assert.That(session.Open(skill, NpcId), Is.True);
        Assert.That(session.Skill, Is.EqualTo(skill));
        Assert.That(session.Slots.Select(slot => slot.Kind), Is.EqualTo(new[]
        {
            CraftSlotKind.Fairy, CraftSlotKind.Blueprint, CraftSlotKind.Tool, CraftSlotKind.Material,
            CraftSlotKind.Material, CraftSlotKind.Material,
        }));
        Assert.That(session.HasRepeatCount, Is.False);
        Assert.That(session.AddRun(), Is.False);
    }

    [Test]
    public void An_analyze_window_has_a_fairy_a_tool_an_equipment_and_a_catalyst_slot()
    {
        var session = new CraftSession();

        Assert.That(session.Open(CraftSkill.Analyze, NpcId), Is.True);
        Assert.That(session.Slots.Select(slot => slot.Kind), Is.EqualTo(new[]
        {
            CraftSlotKind.Fairy, CraftSlotKind.Tool, CraftSlotKind.Equipment, CraftSlotKind.Catalyst,
        }));
        Assert.That(session.HasRepeatCount, Is.False);
    }

    [TestCase(FairySlot, FairyBag)]
    [TestCase(ToolSlot, ToolBag)]
    [TestCase(FirstMaterialSlot, GoatHornBag)]
    public void Until_a_blueprint_is_in_the_other_slots_reject_with_the_blueprint_message(int slot, int bagSlot)
    {
        var session = Open();
        var inventory = FullInventory();

        Assert.That(session.Put(slot, bagSlot, inventory, Items), Is.EqualTo(CraftSlotCheck.NeedsBlueprint));
        Assert.That(session.Slots[slot].Item, Is.Null);
    }

    [Test]
    public void The_blueprint_gate_comes_before_the_item_check_as_in_the_original()
    {
        var session = Open();

        Assert.That(session.Put(FairySlot, FairyCoinBag, FullInventory(), Items),
            Is.EqualTo(CraftSlotCheck.NeedsBlueprint));
    }

    [TestCase(CookingBlueprintBag)]
    [TestCase(SealedBlueprintBag)]
    [TestCase(FairyBag)]
    public void The_blueprint_slot_takes_only_the_manufacturing_blueprint(int bagSlot)
    {
        var session = Open();
        var inventory = FullInventory();

        Assert.That(session.Put(BlueprintSlot, bagSlot, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Put(BlueprintSlot, BlueprintBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.Slots[BlueprintSlot].Item, Is.EqualTo(new CraftSlotItem(BlueprintBag,
            ManufacturingBlueprintId)));
    }

    [TestCase(FairySlot, FairyBag, FairyCoinBag)]
    [TestCase(ToolSlot, ToolBag, CrystalCauldronBag)]
    [TestCase(FirstMaterialSlot, GoatHornBag, AshWoodStripBag)]
    [TestCase(SecondMaterialSlot, AshWoodStripBag, GoatHornBag)]
    [TestCase(ThirdMaterialSlot, ElvenFruitBag, GoatHornBag)]
    public void With_a_blueprint_in_each_slot_takes_only_its_item(int slot, int fittingBag, int otherBag)
    {
        var session = OpenWithBlueprint(out var inventory);

        Assert.That(session.Put(slot, otherBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Slots[slot].Item, Is.Null);
        Assert.That(session.Put(slot, fittingBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.Slots[slot].Item!.BagSlot, Is.EqualTo(fittingBag));
    }

    [Test]
    public void A_click_puts_the_blueprint_first_then_each_item_into_the_first_free_slot_that_takes_it()
    {
        var session = Open();
        var inventory = FullInventory();

        Assert.That(session.PutInFreeSlot(BlueprintBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.PutInFreeSlot(ElvenFruitBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.PutInFreeSlot(FairyBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.PutInFreeSlot(ToolBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));

        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[]
        {
            FairyBag, BlueprintBag, ToolBag, null, null, ElvenFruitBag,
        }));
    }

    [Test]
    public void A_click_on_an_item_before_the_blueprint_rejects_with_the_blueprint_message()
    {
        var session = Open();

        Assert.That(session.PutInFreeSlot(FairyBag, FullInventory(), Items), Is.EqualTo(CraftSlotCheck.NeedsBlueprint));
    }

    [Test]
    public void A_click_on_an_item_that_no_free_slot_takes_rejects()
    {
        var session = OpenWithBlueprint(out var inventory);

        Assert.That(session.PutInFreeSlot(FairyCoinBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.PutInFreeSlot(BlueprintBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects),
            "an item that is already in a slot");
    }

    [Test]
    public void A_take_empties_the_slot()
    {
        var session = OpenFilled(out _);

        Assert.That(session.Take(ToolSlot), Is.True);
        Assert.That(session.Slots[ToolSlot].Item, Is.Null);
        Assert.That(session.Slots[FairySlot].Item, Is.Not.Null);
    }

    [Test]
    public void A_take_of_the_blueprint_empties_all_the_slots()
    {
        var session = OpenFilled(out _);

        Assert.That(session.Take(BlueprintSlot), Is.True);
        Assert.That(session.Slots.Select(slot => slot.Item), Is.All.Null);
        Assert.That(session.UsedBagSlots, Is.Empty);
    }

    [Test]
    public void Start_sends_the_type_the_npc_and_the_bag_slots_with_empty_slots_as_no_bag_slot()
    {
        var session = OpenWithBlueprint(out var inventory);

        session.Put(FairySlot, FairyBag, inventory, Items);
        session.Put(SecondMaterialSlot, AshWoodStripBag, inventory, Items);

        var start = SingleCommand<StartCraftCommand>(session.Start());

        Assert.That(start.Skill, Is.EqualTo(CraftSkill.Manufacturing));
        Assert.That(start.NpcId, Is.EqualTo(NpcId));
        Assert.That(start.BagSlots,
            Is.EqualTo(new int?[] { FairyBag, BlueprintBag, null, null, AshWoodStripBag, null }));
        Assert.That(session.Stage, Is.EqualTo(CraftStage.WaitingForRun));
    }

    [Test]
    public void Start_needs_an_item_in_a_slot()
    {
        var session = Open();

        Assert.That(session.CanStart, Is.False);
        Assert.That(session.Start(), Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
    }

    [Test]
    public void After_start_the_slots_are_locked_and_start_sends_nothing_more()
    {
        var session = OpenFilled(out var inventory);

        session.Start();

        Assert.That(session.AreSlotsLocked, Is.True);
        Assert.That(session.Take(ToolSlot), Is.False);
        Assert.That(session.Put(ToolSlot, ToolBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.PutInFreeSlot(FairyCoinBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Start(), Is.Empty);
    }

    [Test]
    public void A_rejection_gives_the_window_back_to_filling_with_the_slots_kept()
    {
        var session = OpenFilled(out _);

        session.Start();

        Assert.That(session.ReceiveRejection(new CraftRunRejectedEvent(CraftSkill.Manufacturing)), Is.True);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
        Assert.That(session.AreSlotsLocked, Is.False);
        Assert.That(session.Slots.Select(slot => slot.Item), Has.None.Null);
    }

    [Test]
    public void A_run_time_starts_the_run_and_the_window_rejects_a_close()
    {
        var session = StartRun(out _);

        Assert.That(session.Stage, Is.EqualTo(CraftStage.Running));
        Assert.That(session.RunTime, Is.EqualTo(RunTime));
        Assert.That(session.RunTimeLeft, Is.EqualTo(RunTime));
        Assert.That(session.CanClose, Is.False);
        Assert.That(session.Close(), Is.Empty);
        Assert.That(session.IsOpen, Is.True);
        Assert.That(session.AreSlotsLocked, Is.True);
    }

    [Test]
    public void A_run_or_a_rejection_of_another_craft_skill_or_with_no_start_is_ignored()
    {
        var session = OpenFilled(out _);

        Assert.That(session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty)),
            Is.Empty, "no start was sent");
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));

        session.Start();

        Assert.That(session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Cooking, RunTime, string.Empty)), Is.Empty);
        Assert.That(session.ReceiveRejection(new CraftRunRejectedEvent(CraftSkill.Cooking)), Is.False);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.WaitingForRun));
    }

    [Test]
    public void A_server_notice_while_the_start_waits_for_the_run_time_gives_the_window_back_to_filling()
    {
        var session = OpenFilled(out _);

        session.AddRun();
        session.Start();

        Assert.That(session.ReceiveNotice(), Is.True);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
        Assert.That(session.AreSlotsLocked, Is.False);
        Assert.That(session.RepeatCount, Is.EqualTo(1));
        Assert.That(session.CanClose, Is.True);
        Assert.That(session.Slots.Select(slot => slot.Item), Has.None.Null);
    }

    [Test]
    public void A_server_notice_while_filling_or_during_a_run_changes_nothing()
    {
        var session = OpenFilled(out _);

        Assert.That(session.ReceiveNotice(), Is.False);

        session.Start();
        session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty));

        Assert.That(session.ReceiveNotice(), Is.False);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Running));
    }

    [Test]
    public void A_run_time_after_the_notice_sends_the_finish_of_the_start_and_keeps_the_window_filling()
    {
        var session = OpenFilled(out var inventory);

        session.Start();
        session.ReceiveNotice();
        session.Take(ToolSlot);

        var finish = SingleCommand<FinishCraftCommand>(
            session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty)));

        AssertFinish(finish, CraftSkill.Manufacturing, null);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
        Assert.That(session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty)),
            Is.Empty, "the start has its run time");
        Assert.That(session.Put(ToolSlot, ToolBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
    }

    [Test]
    public void A_rejection_after_the_notice_ends_the_wait_of_the_start()
    {
        var session = OpenFilled(out _);

        session.Start();
        session.ReceiveNotice();
        session.ReceiveRejection(new CraftRunRejectedEvent(CraftSkill.Manufacturing));

        Assert.That(session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty)),
            Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
    }

    [Test]
    public void A_close_trigger_while_the_start_waits_sends_the_unlock_and_a_later_run_time_sends_its_finish()
    {
        var session = OpenFilled(out _, CraftSkill.Cooking);

        session.Start();

        Assert.That(session.CloseByTrigger(), Is.EqualTo(new IServerCommand[] { new UnlockCraftCommand() }));
        Assert.That(session.IsOpen, Is.False);

        var finish = SingleCommand<FinishCraftCommand>(
            session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Cooking, RunTime, string.Empty)));

        AssertFinish(finish, CraftSkill.Cooking, 100,
            "the run ends as the end of its time does");
        Assert.That(session.IsOpen, Is.False);
        Assert.That(session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Cooking, RunTime, string.Empty)),
            Is.Empty);
    }

    [Test]
    public void A_run_time_of_another_craft_skill_after_a_close_trigger_sends_nothing()
    {
        var session = OpenFilled(out _);

        session.Start();
        session.CloseByTrigger();

        Assert.That(session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Cooking, RunTime, string.Empty)),
            Is.Empty);
    }

    [Test]
    public void A_rejection_after_a_close_trigger_ends_the_wait_of_the_start()
    {
        var session = OpenFilled(out _);

        session.Start();
        session.CloseByTrigger();

        Assert.That(session.ReceiveRejection(new CraftRunRejectedEvent(CraftSkill.Manufacturing)), Is.False);
        Assert.That(session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty)),
            Is.Empty);
    }

    [Test]
    public void A_run_time_for_the_start_of_a_closed_window_sends_its_finish_while_a_new_window_is_open()
    {
        var session = OpenFilled(out _);

        session.Start();
        session.CloseWithoutUnlock();
        session.Open(CraftSkill.Manufacturing, NpcId + 1);

        var finish = SingleCommand<FinishCraftCommand>(
            session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty)));

        AssertFinish(finish, CraftSkill.Manufacturing, null);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
        Assert.That(session.NpcId, Is.EqualTo(NpcId + 1));
    }

    [Test]
    public void A_close_trigger_while_the_repeat_start_waits_sends_the_unlock_and_a_later_run_time_sends_its_finish()
    {
        var session = OpenFilled(out var inventory);

        session.AddRun();
        RunToResult(session);
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "7"), inventory, Items);

        Assert.That(session.Stage, Is.EqualTo(CraftStage.WaitingForRun));
        Assert.That(session.CanClose, Is.False);
        Assert.That(session.Close(), Is.Empty);
        Assert.That(session.CloseByTrigger(), Is.EqualTo(new IServerCommand[] { new UnlockCraftCommand() }));
        Assert.That(SingleCommand<FinishCraftCommand>(
                session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty)))
            .BagSlots, Is.EqualTo(FullLayout()));
    }

    [Test]
    public void A_close_without_unlock_ends_a_run_as_its_end_does_and_sends_no_unlock()
    {
        var running = StartRun(out _, CraftSkill.Cooking);
        var filling = OpenFilled(out _);

        Assert.That(SingleCommand<FinishCraftCommand>(running.CloseWithoutUnlock()).Answer, Is.EqualTo(100));
        Assert.That(running.IsOpen, Is.False);
        Assert.That(filling.CloseWithoutUnlock(), Is.Empty);
        Assert.That(filling.IsOpen, Is.False);
    }

    [Test]
    public void A_discard_sends_nothing_and_forgets_the_start_that_waits()
    {
        var running = StartRun(out _);
        var waiting = OpenFilled(out _);

        waiting.Start();

        Assert.That(running.Discard(), Is.Empty);
        Assert.That(running.IsOpen, Is.False);
        Assert.That(waiting.Discard(), Is.Empty);
        Assert.That(waiting.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Manufacturing, RunTime, string.Empty)),
            Is.Empty);
    }

    [Test]
    public void The_run_counts_down_and_its_end_sends_the_finish_with_the_start_layout()
    {
        var session = StartRun(out _);

        Assert.That(session.TickRun(TimeSpan.FromSeconds(4)), Is.Empty);
        Assert.That(session.RunTimeLeft, Is.EqualTo(TimeSpan.FromSeconds(6)));

        var finish = SingleCommand<FinishCraftCommand>(session.TickRun(TimeSpan.FromSeconds(7)));

        Assert.That(finish.Skill, Is.EqualTo(CraftSkill.Manufacturing));
        Assert.That(finish.NpcId, Is.EqualTo(NpcId));
        Assert.That(finish.BagSlots, Is.EqualTo(FullLayout()));
        Assert.That(finish.Answer, Is.Null);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.WaitingForResult));
        Assert.That(session.RunTimeLeft, Is.EqualTo(TimeSpan.Zero));
        Assert.That(session.TickRun(TimeSpan.FromSeconds(1)), Is.Empty);
    }

    [Test]
    public void Stop_sends_the_finish_at_once()
    {
        var session = StartRun(out _);

        var finish = SingleCommand<FinishCraftCommand>(session.Stop());

        Assert.That(finish.BagSlots, Is.EqualTo(FullLayout()));
        Assert.That(session.Stage, Is.EqualTo(CraftStage.WaitingForResult));
        Assert.That(session.Stop(), Is.Empty);
    }

    [Test]
    public void Stop_before_the_run_time_sends_nothing()
    {
        var session = OpenFilled(out _);

        session.Start();

        Assert.That(session.Stop(), Is.Empty);
    }

    [Test]
    public void A_result_shows_the_product_and_the_text_and_puts_back_the_inputs_that_are_still_in_the_bag()
    {
        var session = StartRun(out _);
        var after = BuildInventory(Fairy(FairyBag), Blueprint(BlueprintBag), Tool(ToolBag),
            Stack(GoatHornBag, GoatHornId, 5), Stack(AshWoodStripBag, AshWoodStripId, 3),
            Stack(11, ShipFlamerId, 4));

        session.Stop();

        Assert.That(session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "11"), after, Items),
            Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
        Assert.That(session.Result, Is.EqualTo(new CraftResult(true, 11, "11")));
        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[]
        {
            FairyBag, BlueprintBag, ToolBag, GoatHornBag, AshWoodStripBag, null,
        }), "the used-up Elven Fruit stays empty");
    }

    [Test]
    public void A_result_with_a_bag_slot_0_shows_the_product()
    {
        var session = StartRun(out var inventory);

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 0, "5"), inventory, Items);

        Assert.That(session.Result!.ProductBagSlot, Is.EqualTo(0));
    }

    [Test]
    public void A_result_puts_back_no_item_that_another_item_took_the_place_of()
    {
        var session = StartRun(out _);
        var after = BuildInventory(Fairy(FairyBag), Blueprint(BlueprintBag), Stack(ToolBag, FairyCoinId, 3),
            Stack(GoatHornBag, ElvenFruitId, 1), Stack(AshWoodStripBag, AshWoodStripId, 3),
            Stack(ElvenFruitBag, ElvenFruitId, 1));

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, null, string.Empty), after, Items);

        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[]
        {
            FairyBag, BlueprintBag, null, null, AshWoodStripBag, ElvenFruitBag,
        }));
    }

    [Test]
    public void A_result_after_the_blueprint_left_the_bag_or_ran_out_of_uses_puts_back_nothing()
    {
        var session = StartRun(out _);
        var noUses = BuildInventory(Fairy(FairyBag), Blueprint(BlueprintBag, usesLeft: 0), Tool(ToolBag),
            Stack(GoatHornBag, GoatHornId, 5), Stack(AshWoodStripBag, AshWoodStripId, 3),
            Stack(ElvenFruitBag, ElvenFruitId, 1));

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "11"), noUses, Items);

        Assert.That(session.Slots.Select(slot => slot.Item), Is.All.Null);
    }

    [Test]
    public void A_result_of_another_craft_skill_or_with_no_finish_is_ignored()
    {
        var session = StartRun(out var inventory);

        Assert.That(session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "11"), inventory, Items),
            Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Running), "no finish was sent");

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Crafting, 11, "1,2,3"), inventory, Items);

        Assert.That(session.Stage, Is.EqualTo(CraftStage.WaitingForResult));
    }

    [Test]
    public void The_next_start_clears_the_shown_result()
    {
        var session = StartRun(out var inventory);

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "11"), inventory, Items);
        session.Start();

        Assert.That(session.Result, Is.Null);
    }

    [Test]
    public void A_result_shows_in_the_game_until_the_player_takes_an_item_out_and_the_product_stays()
    {
        var session = StartRun(out var inventory);

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "11"), inventory, Items);

        Assert.That(session.GameResult, Is.EqualTo(new CraftResult(true, 11, "11")));

        session.Take(ToolSlot);

        Assert.That(session.GameResult, Is.Null);
        Assert.That(session.Result, Is.EqualTo(new CraftResult(true, 11, "11")), "the product shows until Start");
    }

    [Test]
    public void A_result_shows_in_the_game_until_the_player_puts_an_item_in()
    {
        var session = StartRun(out var inventory);

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, null, "0"), WithoutElvenFruit(),
            Items);

        Assert.That(session.PutInFreeSlot(ElvenFruitBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.GameResult, Is.Null);
    }

    [Test]
    public void A_rejected_put_or_take_keeps_the_result_in_the_game()
    {
        var session = StartRun(out _);
        var after = WithoutElvenFruit();

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "11"), after, Items);

        Assert.That(session.Take(ThirdMaterialSlot), Is.False, "the used-up Elven Fruit left the slot empty");
        Assert.That(session.PutInFreeSlot(FairyBag, after, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.GameResult, Is.Not.Null);
    }

    [Test]
    public void The_next_start_clears_the_result_of_the_game()
    {
        var session = StartRun(out var inventory);

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "11"), inventory, Items);
        session.Start();

        Assert.That(session.GameResult, Is.Null);
    }

    [TestCase("11", 11)]
    [TestCase("1", 1)]
    [TestCase("0", 0)]
    [TestCase("", 0)]
    [TestCase("12", 0)]
    [TestCase("-3", 0)]
    [TestCase("x", 0)]
    public void A_manufacturing_result_text_is_the_quality_from_1_to_11_and_0_for_anything_else(string text, int quality)
    {
        Assert.That(ManufacturingQuality.Parse(text), Is.EqualTo(quality));
    }

    [TestCase(0, "craft.quality.failed")]
    [TestCase(1, "craft.quality.failed")]
    [TestCase(2, "craft.quality.abysmal")]
    [TestCase(7, "craft.quality.fair")]
    [TestCase(11, "craft.quality.perfect")]
    public void Quality_0_and_quality_1_show_the_fail_word(int quality, string key)
    {
        Assert.That(ManufacturingQuality.WordKeyOf(quality), Is.EqualTo(key));
    }

    [Test]
    public void The_repeat_count_goes_up_and_down_and_never_below_1()
    {
        var session = OpenFilled(out _);

        Assert.That(session.HasRepeatCount, Is.True);
        Assert.That(session.RemoveRun(), Is.False);
        Assert.That(session.AddRun(), Is.True);
        Assert.That(session.AddRun(), Is.True);
        Assert.That(session.RepeatCount, Is.EqualTo(3));
        Assert.That(session.RemoveRun(), Is.True);
        Assert.That(session.RepeatCount, Is.EqualTo(2));
    }

    [Test]
    public void The_repeat_count_is_locked_after_start()
    {
        var session = OpenFilled(out _);

        session.Start();

        Assert.That(session.AddRun(), Is.False);
        Assert.That(session.RepeatCount, Is.EqualTo(1));
    }

    [Test]
    public void A_success_with_runs_left_counts_down_and_starts_the_next_run_with_the_refilled_slots()
    {
        var session = OpenFilled(out var inventory);

        session.AddRun();
        session.AddRun();
        RunToResult(session);

        var start = SingleCommand<StartCraftCommand>(session.ReceiveResult(
            new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "9"), inventory, Items));

        Assert.That(start.BagSlots, Is.EqualTo(FullLayout()));
        Assert.That(session.RepeatCount, Is.EqualTo(2));
        Assert.That(session.Stage, Is.EqualTo(CraftStage.WaitingForRun));
        Assert.That(session.Result, Is.EqualTo(new CraftResult(true, 11, "9")),
            "the result shows until the next run time");
    }

    [Test]
    public void The_last_run_ends_the_chain_with_the_count_back_at_1()
    {
        var session = OpenFilled(out var inventory);

        session.AddRun();
        RunToResult(session);
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "9"), inventory, Items);
        RunToResult(session);

        Assert.That(session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "9"), inventory, Items),
            Is.Empty);
        Assert.That(session.RepeatCount, Is.EqualTo(1));
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
    }

    [Test]
    public void A_fail_ends_the_chain_with_the_count_back_at_1()
    {
        var session = OpenFilled(out var inventory);

        session.AddRun();
        RunToResult(session);

        Assert.That(session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, null, "1"), inventory,
            Items), Is.Empty);
        Assert.That(session.RepeatCount, Is.EqualTo(1));
    }

    [Test]
    public void A_rejection_ends_the_chain_with_the_count_back_at_1()
    {
        var session = OpenFilled(out var inventory);

        session.AddRun();
        session.AddRun();
        RunToResult(session);
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Manufacturing, 11, "9"), inventory, Items);
        session.ReceiveRejection(new CraftRunRejectedEvent(CraftSkill.Manufacturing));

        Assert.That(session.RepeatCount, Is.EqualTo(1));
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Filling));
    }

    [Test]
    public void A_material_slot_counts_the_bag_against_the_blueprint_count_of_all_the_runs()
    {
        var session = OpenWithBlueprint(out _);
        var inventory = BuildInventory(Blueprint(BlueprintBag), Stack(GoatHornBag, GoatHornId, 7),
            Stack(SecondGoatHornBag, GoatHornId, 4), Stack(AshWoodStripBag, AshWoodStripId, 2));

        session.AddRun();

        Assert.That(session.CountMaterial(FirstMaterialSlot, inventory), Is.EqualTo(new CraftMaterialCount(11, 10)));
        Assert.That(session.CountMaterial(SecondMaterialSlot, inventory), Is.EqualTo(new CraftMaterialCount(2, 6)));
        Assert.That(session.CountMaterial(ThirdMaterialSlot, inventory), Is.EqualTo(new CraftMaterialCount(0, 2)));
        Assert.That(session.CountMaterial(FairySlot, inventory), Is.Null);
    }

    [Test]
    public void With_no_blueprint_the_material_slots_count_nothing()
    {
        var session = Open();

        Assert.That(session.CountMaterial(FirstMaterialSlot, FullInventory()), Is.Null);
    }

    [Test]
    public void A_bag_change_while_filling_empties_the_slots_whose_item_left_and_all_slots_when_the_blueprint_left()
    {
        var session = OpenFilled(out _);

        session.ClearChangedItems(BuildInventory(Fairy(FairyBag), Blueprint(BlueprintBag),
            Stack(GoatHornBag, GoatHornId, 10), Stack(AshWoodStripBag, AshWoodStripId, 6),
            Stack(ElvenFruitBag, ElvenFruitId, 2)));

        Assert.That(session.Slots[ToolSlot].Item, Is.Null);
        Assert.That(session.Slots[FairySlot].Item, Is.Not.Null);

        session.ClearChangedItems(BuildInventory(Fairy(FairyBag)));

        Assert.That(session.Slots.Select(slot => slot.Item), Is.All.Null);
    }

    [Test]
    public void A_bag_change_during_a_run_keeps_the_slots_for_the_result()
    {
        var session = StartRun(out _);

        session.ClearChangedItems(BuildInventory());

        Assert.That(session.Slots.Select(slot => slot.Item), Has.None.Null);
    }

    [Test]
    public void A_close_while_filling_sends_the_unlock()
    {
        var session = OpenFilled(out _);

        Assert.That(session.Close(), Is.EqualTo(new IServerCommand[] { new UnlockCraftCommand() }));
        Assert.That(session.IsOpen, Is.False);
        Assert.That(session.Slots, Is.Empty);
        Assert.That(session.UsedBagSlots, Is.Empty);
    }

    [Test]
    public void The_window_rejects_a_close_while_the_start_waits_for_the_run_time()
    {
        var session = OpenFilled(out _);

        session.Start();

        Assert.That(session.CanClose, Is.False);
        Assert.That(session.Close(), Is.Empty);
        Assert.That(session.IsOpen, Is.True);
    }

    [Test]
    public void A_close_while_the_finish_waits_for_the_result_sends_the_unlock()
    {
        var session = StartRun(out _);

        session.Stop();

        Assert.That(session.CanClose, Is.True);
        Assert.That(session.Close(), Is.EqualTo(new IServerCommand[] { new UnlockCraftCommand() }));
    }

    [Test]
    public void A_close_trigger_during_a_run_ends_the_run_as_its_end_does_then_sends_the_unlock()
    {
        var session = StartRun(out _);

        var commands = session.CloseByTrigger();

        Assert.That(commands, Has.Count.EqualTo(2));
        Assert.That(((FinishCraftCommand)commands[0]).BagSlots, Is.EqualTo(FullLayout()));
        Assert.That(commands[1], Is.EqualTo(new UnlockCraftCommand()));
        Assert.That(session.IsOpen, Is.False);
    }

    [Test]
    public void A_close_trigger_while_filling_sends_the_unlock()
    {
        var session = OpenFilled(out _);

        Assert.That(session.CloseByTrigger(), Is.EqualTo(new IServerCommand[]
        {
            new UnlockCraftCommand(),
        }));
    }

    [Test]
    public void A_closed_window_sends_nothing_and_takes_no_event()
    {
        var session = new CraftSession();
        var inventory = FullInventory();

        Assert.That(session.Close(), Is.Empty);
        Assert.That(session.CloseByTrigger(), Is.Empty);
        Assert.That(session.Start(), Is.Empty);
        Assert.That(session.Put(FairySlot, FairyBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.ReceiveRejection(new CraftRunRejectedEvent(CraftSkill.Manufacturing)), Is.False);
    }


    [TestCase(CraftSkill.Cooking, CraftingBlueprintBag)]
    [TestCase(CraftSkill.Cooking, ManufacturingBlueprintBag)]
    [TestCase(CraftSkill.Cooking, SealedBlueprintBag)]
    [TestCase(CraftSkill.Crafting, CookingBlueprintBag)]
    [TestCase(CraftSkill.Crafting, ManufacturingBlueprintBag)]
    [TestCase(CraftSkill.Crafting, SealedBlueprintBag)]
    public void The_blueprint_slot_of_cooking_and_crafting_takes_only_its_own_blueprint(CraftSkill skill,
        int otherBlueprintBag)
    {
        var session = Open(skill);
        var inventory = FullInventory(skill);

        Assert.That(session.Put(BlueprintSlot, otherBlueprintBag, inventory, Items),
            Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Put(BlueprintSlot, BlueprintBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
    }

    [TestCase(CraftSkill.Cooking, BlackHoleCrystalBag)]
    [TestCase(CraftSkill.Cooking, AntiMatterCrystalBag)]
    [TestCase(CraftSkill.Crafting, CrystalCauldronBag)]
    [TestCase(CraftSkill.Crafting, ParticleCrystalBag)]
    public void The_tool_slot_of_cooking_and_crafting_takes_only_its_own_tool(CraftSkill skill, int otherToolBag)
    {
        var session = OpenWithBlueprint(out var inventory, skill);

        Assert.That(session.Put(ToolSlot, otherToolBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Put(ToolSlot, ToolBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
    }

    [TestCase(CraftSkill.Cooking)]
    [TestCase(CraftSkill.Crafting)]
    public void Cooking_and_crafting_need_the_blueprint_first_then_take_the_fairy_and_the_materials_it_names(
        CraftSkill skill)
    {
        var session = Open(skill);
        var inventory = FullInventory(skill);

        Assert.That(session.Put(FairySlot, FairyBag, inventory, Items), Is.EqualTo(CraftSlotCheck.NeedsBlueprint));
        Assert.That(session.Put(FirstMaterialSlot, GoatHornBag, inventory, Items),
            Is.EqualTo(CraftSlotCheck.NeedsBlueprint));

        session.Put(BlueprintSlot, BlueprintBag, inventory, Items);

        Assert.That(session.Put(FairySlot, FairyCoinBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Put(FirstMaterialSlot, AshWoodStripBag, inventory, Items),
            Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Put(FairySlot, FairyBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.Put(FirstMaterialSlot, GoatHornBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.Put(SecondMaterialSlot, AshWoodStripBag, inventory, Items),
            Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.Put(ThirdMaterialSlot, ElvenFruitBag, inventory, Items),
            Is.EqualTo(CraftSlotCheck.Accepts));
    }

    [Test]
    public void Analyze_has_no_blueprint_gate_and_takes_a_fairy_and_only_the_particle_crystal()
    {
        var session = Open(CraftSkill.Analyze);
        var inventory = FullInventory(CraftSkill.Analyze);

        Assert.That(session.Put(AnalyzeFairySlot, FairyCoinBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Put(AnalyzeFairySlot, FairyBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.Put(AnalyzeToolSlot, BlackHoleCrystalBag, inventory, Items),
            Is.EqualTo(CraftSlotCheck.Rejects));
        Assert.That(session.Put(AnalyzeToolSlot, ParticleCrystalBag, inventory, Items),
            Is.EqualTo(CraftSlotCheck.Accepts));
    }

    [TestCase(1, true)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    [TestCase(4, true)]
    [TestCase(7, true)]
    [TestCase(9, true)]
    [TestCase(11, true)]
    [TestCase(20, true)]
    [TestCase(22, true)]
    [TestCase(23, true)]
    [TestCase(24, true)]
    [TestCase(27, true)]
    [TestCase(5, false)]
    [TestCase(8, false)]
    [TestCase(10, false)]
    [TestCase(21, false)]
    [TestCase(25, false)]
    [TestCase(26, false)]
    [TestCase(59, false)]
    public void The_equipment_slot_of_analyze_takes_only_the_item_types_of_the_original(int typeId, bool isTaken)
    {
        var session = Open(CraftSkill.Analyze);
        var item = new ItemEntry { Id = SwordId, Name = "Item", TypeId = typeId };

        Assert.That(session.Check(EquipmentSlot, item, FullInventory(CraftSkill.Analyze)),
            Is.EqualTo(isTaken ? CraftSlotCheck.Accepts : CraftSlotCheck.Rejects));
    }

    [TestCase(2_624, false)]
    [TestCase(2_625, true)]
    [TestCase(2_632, true)]
    [TestCase(2_639, true)]
    [TestCase(2_640, false)]
    public void The_catalyst_slot_of_analyze_takes_only_items_2625_to_2639(int itemId, bool isTaken)
    {
        var session = Open(CraftSkill.Analyze);
        var item = new ItemEntry { Id = itemId, Name = "Item", TypeId = 41 };

        Assert.That(session.Check(CatalystSlot, item, FullInventory(CraftSkill.Analyze)),
            Is.EqualTo(isTaken ? CraftSlotCheck.Accepts : CraftSlotCheck.Rejects));
    }

    [Test]
    public void A_click_puts_analyze_items_into_their_slots()
    {
        var session = Open(CraftSkill.Analyze);
        var inventory = FullInventory(CraftSkill.Analyze);

        Assert.That(session.PutInFreeSlot(CatalystBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.PutInFreeSlot(EquipmentBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.PutInFreeSlot(ParticleCrystalBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.PutInFreeSlot(FairyBag, inventory, Items), Is.EqualTo(CraftSlotCheck.Accepts));
        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(AnalyzeLayout()));
    }

    [Test]
    public void Cooking_start_and_finish_send_the_six_slots()
    {
        var session = OpenFilled(out _, CraftSkill.Cooking);

        var start = SingleCommand<StartCraftCommand>(session.Start());

        session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Cooking, RunTime, string.Empty));

        var finish = SingleCommand<FinishCraftCommand>(session.Stop());

        Assert.That(start.Skill, Is.EqualTo(CraftSkill.Cooking));
        Assert.That(start.BagSlots, Is.EqualTo(FullLayout()));
        Assert.That(finish.Skill, Is.EqualTo(CraftSkill.Cooking));
        Assert.That(finish.NpcId, Is.EqualTo(NpcId));
        Assert.That(finish.BagSlots, Is.EqualTo(FullLayout()));
    }

    [TestCase(0, 0)]
    [TestCase(2_500, 25)]
    [TestCase(7_490, 74)]
    [TestCase(7_500, 75)]
    [TestCase(9_999, 99)]
    public void Cooking_stop_sends_the_percent_of_the_run_time_that_passed(int passedMilliseconds, int percent)
    {
        var session = StartRun(out _, CraftSkill.Cooking);

        session.TickRun(TimeSpan.FromMilliseconds(passedMilliseconds));

        Assert.That(SingleCommand<FinishCraftCommand>(session.Stop()).Answer, Is.EqualTo(percent));
    }

    [Test]
    public void The_end_of_the_cooking_time_sends_100()
    {
        var session = StartRun(out _, CraftSkill.Cooking);

        session.TickRun(TimeSpan.FromSeconds(6));

        Assert.That(SingleCommand<FinishCraftCommand>(session.TickRun(TimeSpan.FromSeconds(4))).Answer,
            Is.EqualTo(100));
    }

    [Test]
    public void A_close_trigger_during_a_cooking_run_sends_100_as_the_end_of_the_time_does()
    {
        var session = StartRun(out _, CraftSkill.Cooking);

        session.TickRun(TimeSpan.FromSeconds(3));

        Assert.That(((FinishCraftCommand)session.CloseByTrigger()[0]).Answer, Is.EqualTo(100));
    }

    [Test]
    public void Crafting_has_no_stop()
    {
        var session = StartRun(out _, CraftSkill.Crafting);

        Assert.That(session.Stop(), Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Running));
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public void A_crafting_bet_sends_the_finish_with_1_for_big_and_0_for_small(bool isBig, int answer)
    {
        var session = StartRun(out _, CraftSkill.Crafting);

        var finish = SingleCommand<FinishCraftCommand>(session.Bet(isBig));

        Assert.That(finish.Skill, Is.EqualTo(CraftSkill.Crafting));
        Assert.That(finish.BagSlots, Is.EqualTo(FullLayout()));
        Assert.That(finish.Answer, Is.EqualTo(answer));
        Assert.That(session.Stage, Is.EqualTo(CraftStage.WaitingForResult));
        Assert.That(session.Bet(isBig), Is.Empty);
    }

    [TestCase(CraftSkill.Manufacturing)]
    [TestCase(CraftSkill.Cooking)]
    [TestCase(CraftSkill.Analyze)]
    public void Only_crafting_takes_a_bet(CraftSkill skill)
    {
        var session = StartRun(out _, skill);

        Assert.That(session.Bet(true), Is.Empty);
        Assert.That(session.Stage, Is.EqualTo(CraftStage.Running));
    }

    [Test]
    public void A_crafting_bet_before_the_run_time_sends_nothing()
    {
        var session = OpenFilled(out _, CraftSkill.Crafting);

        session.Start();

        Assert.That(session.Bet(true), Is.Empty);
    }

    [Test]
    public void The_end_of_the_crafting_time_sends_a_random_bet()
    {
        var bets = Enumerable.Range(0, BetSampleCount)
            .Select(_ => SingleCommand<FinishCraftCommand>(StartRun(out var _, CraftSkill.Crafting).TickRun(RunTime))
                .Answer)
            .ToHashSet();

        Assert.That(bets, Is.EquivalentTo(new int?[] { 0, 1 }));
    }

    [Test]
    public void A_close_trigger_during_a_crafting_run_sends_a_random_bet()
    {
        var bets = Enumerable.Range(0, BetSampleCount)
            .Select(_ => ((FinishCraftCommand)StartRun(out var _, CraftSkill.Crafting).CloseByTrigger()[0]).Answer)
            .ToHashSet();

        Assert.That(bets, Is.EquivalentTo(new int?[] { 0, 1 }));
    }

    [Test]
    public void Analyze_start_and_finish_send_the_four_slots_and_no_answer()
    {
        var session = OpenFilled(out _, CraftSkill.Analyze);

        var start = SingleCommand<StartCraftCommand>(session.Start());

        session.ReceiveRun(new CraftRunStartedEvent(CraftSkill.Analyze, RunTime, "54321"));

        var stop = SingleCommand<FinishCraftCommand>(session.Stop());

        Assert.That(start.Skill, Is.EqualTo(CraftSkill.Analyze));
        Assert.That(start.BagSlots, Is.EqualTo(AnalyzeLayout()));
        Assert.That(stop.BagSlots, Is.EqualTo(AnalyzeLayout()));
        Assert.That(stop.Answer, Is.Null);
    }

    [Test]
    public void The_end_of_the_analyze_time_sends_the_finish_with_no_answer()
    {
        var session = StartRun(out _, CraftSkill.Analyze, runText: "54321");

        Assert.That(session.RunText, Is.EqualTo("54321"), "the target number");

        var finish = SingleCommand<FinishCraftCommand>(session.TickRun(RunTime));

        Assert.That(finish.Skill, Is.EqualTo(CraftSkill.Analyze));
        Assert.That(finish.Answer, Is.Null);
    }

    [TestCase(CraftSkill.Cooking, "57")]
    [TestCase(CraftSkill.Crafting, "6,5,4")]
    public void A_cooking_or_crafting_result_shows_the_product_and_puts_back_the_inputs_that_are_still_in_the_bag(
        CraftSkill skill, string text)
    {
        var session = StartRun(out _, skill);
        var after = BuildInventory(Fairy(FairyBag), Blueprint(BlueprintBag, blueprintId: BlueprintIdOf(skill)),
            Stack(ToolBag, ToolIdOf(skill), 1), Stack(GoatHornBag, GoatHornId, 5),
            Stack(AshWoodStripBag, AshWoodStripId, 3), Stack(11, ShipFlamerId, 1));

        session.TickRun(RunTime);
        session.ReceiveResult(new CraftFinishedEvent(skill, 11, text), after, Items);

        Assert.That(session.Result, Is.EqualTo(new CraftResult(true, 11, text)));
        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[]
        {
            FairyBag, BlueprintBag, ToolBag, GoatHornBag, AshWoodStripBag, null,
        }));
    }

    [Test]
    public void An_analyze_result_shows_the_server_number_and_puts_back_the_inputs_that_are_still_in_the_bag()
    {
        var session = StartRun(out _, CraftSkill.Analyze, runText: "54321");
        var after = BuildInventory(Fairy(FairyBag), Stack(ParticleCrystalBag, ParticleCrystalId, 1),
            Stack(CatalystBag, CatalystId, 1), Stack(EquipmentBag, FairyCoinId, 3));

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Analyze, 1, "12345"), after, Items);

        Assert.That(session.Result, Is.EqualTo(new CraftResult(true, null, "12345")),
            "the analyze result 1 is the success of end_fenjie_item, not a bag slot");
        Assert.That(session.Slots.Select(slot => slot.Item?.BagSlot), Is.EqualTo(new int?[]
        {
            FairyBag, ParticleCrystalBag, null, CatalystBag,
        }), "an item that is no equipment took the place of the broken equipment");
    }

    [Test]
    public void A_failed_analyze_result_is_no_success()
    {
        var session = StartRun(out var inventory, CraftSkill.Analyze, runText: "54321");

        session.Stop();
        session.ReceiveResult(new CraftFinishedEvent(CraftSkill.Analyze, null, "12345"), inventory, Items);

        Assert.That(session.Result, Is.EqualTo(new CraftResult(false, null, "12345")));
    }

    private static void RunToResult(CraftSession session)
    {
        if (session.Stage == CraftStage.Filling)
        {
            session.Start();
        }

        session.ReceiveRun(new CraftRunStartedEvent(session.Skill, RunTime, string.Empty));
        session.Stop();
    }

    private static CharacterInventory WithoutElvenFruit()
    {
        return BuildInventory(Fairy(FairyBag), Blueprint(BlueprintBag), Tool(ToolBag),
            Stack(GoatHornBag, GoatHornId, 5), Stack(AshWoodStripBag, AshWoodStripId, 3));
    }

    private static int?[] FullLayout()
    {
        return [FairyBag, BlueprintBag, ToolBag, GoatHornBag, AshWoodStripBag, ElvenFruitBag];
    }

    private static int?[] AnalyzeLayout()
    {
        return [FairyBag, ParticleCrystalBag, EquipmentBag, CatalystBag];
    }

    private static void AssertFinish(FinishCraftCommand finish, CraftSkill skill, int? answer, string message = "")
    {
        Assert.That(finish.Skill, Is.EqualTo(skill), message);
        Assert.That(finish.NpcId, Is.EqualTo(NpcId), message);
        Assert.That(finish.BagSlots, Is.EqualTo(FullLayout()), message);
        Assert.That(finish.Answer, Is.EqualTo(answer), message);
    }

    private static TCommand SingleCommand<TCommand>(IReadOnlyList<IServerCommand> commands)
        where TCommand : IServerCommand
    {
        Assert.That(commands, Has.Count.EqualTo(1));

        return (TCommand)commands.Single();
    }

    private static CraftSession StartRun(out CharacterInventory inventory,
        CraftSkill skill = CraftSkill.Manufacturing, string runText = "")
    {
        var session = OpenFilled(out inventory, skill);

        session.Start();
        session.ReceiveRun(new CraftRunStartedEvent(skill, RunTime, runText));

        return session;
    }

    private static CraftSession OpenFilled(out CharacterInventory inventory,
        CraftSkill skill = CraftSkill.Manufacturing)
    {
        if (skill == CraftSkill.Analyze)
        {
            var analyze = Open(skill);
            inventory = FullInventory(skill);
            analyze.Put(AnalyzeFairySlot, FairyBag, inventory, Items);
            analyze.Put(AnalyzeToolSlot, ParticleCrystalBag, inventory, Items);
            analyze.Put(EquipmentSlot, EquipmentBag, inventory, Items);
            analyze.Put(CatalystSlot, CatalystBag, inventory, Items);

            return analyze;
        }

        var session = OpenWithBlueprint(out inventory, skill);

        session.Put(FairySlot, FairyBag, inventory, Items);
        session.Put(ToolSlot, ToolBag, inventory, Items);
        session.Put(FirstMaterialSlot, GoatHornBag, inventory, Items);
        session.Put(SecondMaterialSlot, AshWoodStripBag, inventory, Items);
        session.Put(ThirdMaterialSlot, ElvenFruitBag, inventory, Items);

        return session;
    }

    private static CraftSession OpenWithBlueprint(out CharacterInventory inventory,
        CraftSkill skill = CraftSkill.Manufacturing)
    {
        var session = Open(skill);

        inventory = FullInventory(skill);
        session.Put(BlueprintSlot, BlueprintBag, inventory, Items);

        return session;
    }

    private static CraftSession Open(CraftSkill skill = CraftSkill.Manufacturing)
    {
        var session = new CraftSession();

        session.Open(skill, NpcId);

        return session;
    }

    private static CharacterInventory FullInventory(CraftSkill skill = CraftSkill.Manufacturing)
    {
        return BuildInventory(Fairy(FairyBag), Blueprint(BlueprintBag, blueprintId: BlueprintIdOf(skill)),
            Stack(ToolBag, ToolIdOf(skill), 1), Stack(GoatHornBag, GoatHornId, 10),
            Stack(AshWoodStripBag, AshWoodStripId, 6), Stack(ElvenFruitBag, ElvenFruitId, 2),
            Stack(CookingBlueprintBag, CookingBlueprintId, 1), Stack(CrystalCauldronBag, CrystalCauldronId, 1),
            Stack(SealedBlueprintBag, SealedBlueprintId, 1), Stack(FairyCoinBag, FairyCoinId, 20),
            Stack(ManufacturingBlueprintBag, ManufacturingBlueprintId, 1),
            Stack(CraftingBlueprintBag, CraftingBlueprintId, 1), Stack(BlackHoleCrystalBag, BlackHoleCrystalId, 1),
            Stack(AntiMatterCrystalBag, AntiMatterCrystalId, 1), Stack(ParticleCrystalBag, ParticleCrystalId, 1),
            Stack(EquipmentBag, SwordId, 1), Stack(CatalystBag, CatalystId, 1));
    }

    private static int BlueprintIdOf(CraftSkill skill)
    {
        return skill switch
        {
            CraftSkill.Cooking => CookingBlueprintId,
            CraftSkill.Crafting => CraftingBlueprintId,
            _ => ManufacturingBlueprintId,
        };
    }

    private static int ToolIdOf(CraftSkill skill)
    {
        return skill switch
        {
            CraftSkill.Cooking => CrystalCauldronId,
            CraftSkill.Crafting => AntiMatterCrystalId,
            CraftSkill.Analyze => ParticleCrystalId,
            _ => BlackHoleCrystalId,
        };
    }

    private static BagSlot Fairy(int bagSlot)
    {
        return Stack(bagSlot, FairyId, 1);
    }

    private static BagSlot Tool(int bagSlot)
    {
        return Stack(bagSlot, BlackHoleCrystalId, 1);
    }

    private static BagSlot Blueprint(int bagSlot, int usesLeft = 6, int blueprintId = ManufacturingBlueprintId)
    {
        return new BagSlot(bagSlot, new BagItem(blueprintId, 0, 1, 0, 0, 9, 101, 0, true, true, false, 0,
            50_030_010, 0, new Dictionary<CharacterStat, float>
            {
                [CharacterStat.Strength] = GoatHornId, [CharacterStat.Constitution] = AshWoodStripId,
                [CharacterStat.Accuracy] = ElvenFruitId, [CharacterStat.Agility] = ShipFlamerId,
                [CharacterStat.Spirit] = usesLeft,
            }, RawDurability: 1, RawMaxDurability: 1));
    }

    private static BagSlot Stack(int bagSlot, int itemId, int count)
    {
        return new BagSlot(bagSlot, new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>()));
    }

    private static CharacterInventory BuildInventory(params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "Player", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "Player");

        return new CharacterInventory(new MapEnteredEvent("magicsea", EnterType.Carry, player,
            new BagSync(BagCapacity, slots), false, new BagItem?[CharacterInventory.EquipmentSlotCount], [],
            player.WorldId));
    }
}
