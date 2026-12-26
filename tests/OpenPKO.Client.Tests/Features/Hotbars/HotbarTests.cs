using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Bag;
using OpenPKO.Client.Features.Hotbars;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.Hotbars;

public class HotbarTests
{
    private const uint PlayerId = 40;

    private const int BreakArmor = 222;

    private const int HeavyStrike = 61;

    private const int Woodcutting = 280;

    private const int Fishing = 281;

    private const int Cannon = 300;

    private const int TempestSlash = 43;

    private const int MissingSkill = 999;

    private const int Stealth = 123;

    private const int Replicate = 244;

    private const int StealthState = 43;

    private const int ThunderstormState = 9;

    private const int PotionCell = 7;

    private static readonly BagItem Potion = BuildItem(1_847, count: 10);

    private static readonly BagItem Elixir = BuildItem(1_848, count: 3);

    private static readonly BagItem Rum = BuildItem(3_100, count: 5);

    private static readonly BagItem Tea = BuildItem(3_200, count: 2);

    private static readonly BagItem Grenade = BuildItem(1_135, count: 4);

    private static readonly DateTime Now = new(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc);

    private static readonly BagItem Sword = BuildItem(289);

    private static readonly BagItem OldSword = BuildItem(290);

    private static readonly BagItem ThunderCoral = BuildItem(498);

    private static readonly ItemTable Items = new([
        new ItemEntry
        {
            Id = Potion.ItemId, Name = "Potion", TypeId = 31, MaxStackSize = 99,
            Use = new ItemUse { Script = "ItemUse_Potion", Cooldown = 10f },
        },
        new ItemEntry
        {
            Id = Grenade.ItemId, Name = "Grenade", TypeId = 71, MaxStackSize = 99,
            Use = new ItemUse { SkillId = Fishing },
        },
        new ItemEntry { Id = Elixir.ItemId, Name = "Elixir", TypeId = 31, MaxStackSize = 99 },
        new ItemEntry { Id = Rum.ItemId, Name = "Rum", TypeId = 31, MaxStackSize = 99 },
        new ItemEntry { Id = Tea.ItemId, Name = "Tea", TypeId = 31, MaxStackSize = 99 },
        new ItemEntry { Id = Sword.ItemId, Name = "Sword", TypeId = 1, MaxStackSize = 1, EquipSlots = [9, 6] },
        new ItemEntry { Id = OldSword.ItemId, Name = "Old Sword", TypeId = 1, MaxStackSize = 1, EquipSlots = [9, 6] },
        new ItemEntry { Id = ThunderCoral.ItemId, Name = "Novice Thunder Coral", TypeId = 29, MaxStackSize = 1 },
    ]);

    private static readonly SkillStateTable States = new([
        new SkillStateEntry { Id = StealthState, Name = "Stealth" },
        new SkillStateEntry
        {
            Id = ThunderstormState, Name = "Thunderstorm", ChargedEquipSlot = (int)EquipmentSlot.Ring1,
        },
    ]);

    private readonly List<IServerCommand> _sent = [];

    private readonly List<int> _usedSkills = [];

    private readonly List<UsedItem> _usedItems = [];

    private CharacterInventory _inventory = null!;

    private SkillTable _skills = null!;

    private SkillBag _skillBag = null!;

    private ArmedSkill _armedSkill = null!;

    private Hotbar _bar = null!;

    [SetUp]
    public void BuildBar()
    {
        _sent.Clear();
        _usedSkills.Clear();
        _usedItems.Clear();
        _skills = new SkillTable([
            Skill(BreakArmor, SkillCategory.Fight), Skill(HeavyStrike, SkillCategory.Fight),
            Skill(Woodcutting, SkillCategory.LandLife), Skill(Fishing, SkillCategory.SeaLife),
            Skill(Cannon, SkillCategory.Sail), Skill(TempestSlash, SkillCategory.Fight, SkillType.Passive),
            ToggleSkill(Stealth), ToggleSkill(Replicate),
        ]);
        _skillBag = new SkillBag();
        _skillBag.Change(new SkillBagChangedEvent(PlayerId, SkillBagSyncType.Initial, 25,
            _skills.Select(skill => new BagSkill(skill.Id, true, 1, 0, 0, 0, 0f, CastArea.None)).ToArray()));
        _armedSkill = new ArmedSkill();
        BuildBar(new BagSlot(PotionCell, Potion));
    }

    [Test]
    public void A_load_keeps_the_36_slots_and_empties_each_skill_slot_and_item_slot_with_nothing_behind_it()
    {
        var slots = Enumerable.Repeat(HotbarSlot.Empty, Hotbar.SlotCount).ToArray();
        slots[0] = FightSkill(BreakArmor);
        slots[3] = FightSkill(MissingSkill);
        slots[13] = ItemAt(PotionCell);
        slots[20] = ItemAt(8);
        slots[30] = new HotbarSlot(HotbarSlotType.LifeSkill, MissingSkill);
        slots[35] = ItemAt(48);

        _bar.Load(PlayerId, slots);

        var expected = slots.ToArray();
        expected[3] = HotbarSlot.Empty;
        expected[20] = HotbarSlot.Empty;
        expected[30] = HotbarSlot.Empty;
        expected[35] = HotbarSlot.Empty;
        Assert.That(_bar.Slots, Is.EqualTo(expected));
        Assert.That(SentSlots(), Is.EqualTo(new[] { Cleared(3), Cleared(20), Cleared(30), Cleared(35) }));
        Assert.That(_bar.FindItem(13)?.Name, Is.EqualTo("Potion"));
        Assert.That(_bar.FindItem(20), Is.Null);
        Assert.That(_sent.OfType<SetHotbarSlotCommand>().Select(command => command.WorldId), Is.All.EqualTo(PlayerId));
    }

    [Test]
    public void A_load_of_a_short_list_leaves_the_other_slots_empty()
    {
        _bar.Load(PlayerId, [FightSkill(BreakArmor)]);

        Assert.That(_bar.Slots, Has.Count.EqualTo(36));
        Assert.That(_bar.Slots[0], Is.EqualTo(FightSkill(BreakArmor)));
        Assert.That(_bar.Slots.Skip(1), Is.All.EqualTo(HotbarSlot.Empty));
        Assert.That(_sent, Is.Empty);
    }

    [Test]
    public void A_new_skill_in_the_skill_bag_does_not_go_on_the_bar()
    {
        _bar.Load(PlayerId, []);

        _skillBag.Change(new SkillBagChangedEvent(PlayerId, SkillBagSyncType.Add, 25,
            [new BagSkill(500, true, 1, 0, 0, 0, 0f, CastArea.None)]));

        Assert.That(_bar.Slots, Is.All.EqualTo(HotbarSlot.Empty));
        Assert.That(_sent, Is.Empty);
    }

    [TestCase(BreakArmor, HotbarSlotType.FightSkill)]
    [TestCase(Woodcutting, HotbarSlotType.LifeSkill)]
    [TestCase(Fishing, HotbarSlotType.LifeSkill)]
    [TestCase(Cannon, HotbarSlotType.SailSkill)]
    public void A_skill_put_on_a_slot_takes_its_slot_type_from_the_skill_category(int skillId, HotbarSlotType type)
    {
        _bar.Load(PlayerId, []);

        var isPut = _bar.PutSkill(14, skillId);

        Assert.That(isPut, Is.True);
        Assert.That(_bar.Slots[14], Is.EqualTo(new HotbarSlot(type, skillId)));
        Assert.That(SentSlots(), Is.EqualTo(new[] { new SentSlot(14, new HotbarSlot(type, skillId)) }));
    }

    [Test]
    public void A_skill_put_on_a_full_slot_replaces_it_and_the_same_skill_can_go_on_more_slots()
    {
        _bar.Load(PlayerId, [FightSkill(HeavyStrike), ItemAt(PotionCell)]);

        _bar.PutSkill(0, BreakArmor);
        _bar.PutSkill(1, BreakArmor);
        _bar.PutSkill(24, BreakArmor);

        Assert.That(_bar.Slots.Take(2), Is.All.EqualTo(FightSkill(BreakArmor)));
        Assert.That(_bar.Slots[24], Is.EqualTo(FightSkill(BreakArmor)));
        Assert.That(SentSlots(), Is.EqualTo(new[]
        {
            new SentSlot(0, FightSkill(BreakArmor)), new SentSlot(1, FightSkill(BreakArmor)),
            new SentSlot(24, FightSkill(BreakArmor)),
        }));
    }

    [Test]
    public void A_passive_skill_or_a_skill_not_in_the_skill_table_is_refused_with_no_packet()
    {
        _bar.Load(PlayerId, [FightSkill(HeavyStrike)]);

        Assert.That(_bar.PutSkill(0, TempestSlash), Is.False);
        Assert.That(_bar.PutSkill(1, MissingSkill), Is.False);
        Assert.That(_bar.Slots[0], Is.EqualTo(FightSkill(HeavyStrike)));
        Assert.That(_bar.Slots[1], Is.EqualTo(HotbarSlot.Empty));
        Assert.That(_sent, Is.Empty);
    }

    [Test]
    public void A_slot_moved_on_a_full_slot_swaps_the_two_and_sends_the_target_first()
    {
        _bar.Load(PlayerId, [FightSkill(BreakArmor), FightSkill(HeavyStrike)]);

        _bar.Move(0, 1);

        Assert.That(_bar.Slots[0], Is.EqualTo(FightSkill(HeavyStrike)));
        Assert.That(_bar.Slots[1], Is.EqualTo(FightSkill(BreakArmor)));
        Assert.That(SentSlots(), Is.EqualTo(new[]
        {
            new SentSlot(1, FightSkill(BreakArmor)), new SentSlot(0, FightSkill(HeavyStrike)),
        }));
    }

    [Test]
    public void A_slot_moved_on_an_empty_slot_moves_and_sends_the_target_then_the_empty_source()
    {
        _bar.Load(PlayerId, [FightSkill(BreakArmor)]);

        _bar.Move(0, 30);

        Assert.That(_bar.Slots[0], Is.EqualTo(HotbarSlot.Empty));
        Assert.That(_bar.Slots[30], Is.EqualTo(FightSkill(BreakArmor)));
        Assert.That(SentSlots(), Is.EqualTo(new[] { new SentSlot(30, FightSkill(BreakArmor)), Cleared(0) }));
    }

    [Test]
    public void A_slot_moved_on_itself_changes_nothing()
    {
        _bar.Load(PlayerId, [FightSkill(BreakArmor)]);

        _bar.Move(0, 0);

        Assert.That(_bar.Slots[0], Is.EqualTo(FightSkill(BreakArmor)));
        Assert.That(_sent, Is.Empty);
    }

    [Test]
    public void A_clear_empties_the_slot_with_a_type_0_packet_and_a_clear_of_an_empty_slot_sends_nothing()
    {
        _bar.Load(PlayerId, [FightSkill(BreakArmor)]);

        _bar.Clear(0);
        _bar.Clear(0);

        Assert.That(_bar.Slots[0], Is.EqualTo(HotbarSlot.Empty));
        Assert.That(SentSlots(), Is.EqualTo(new[] { Cleared(0) }));
    }

    [Test]
    public void The_main_bar_keys_use_the_page_that_shows_and_the_second_bar_keys_use_slots_24_to_35()
    {
        Assert.That(_bar.Page, Is.Zero);
        Assert.That(_bar.ToMainBarIndex(0), Is.EqualTo(0));
        Assert.That(_bar.ToSecondBarIndex(11), Is.EqualTo(35));

        _bar.TurnPage();

        Assert.That(_bar.Page, Is.EqualTo(1));
        Assert.That(_bar.ToMainBarIndex(0), Is.EqualTo(12));
        Assert.That(_bar.ToMainBarIndex(11), Is.EqualTo(23));
        Assert.That(_bar.ToSecondBarIndex(0), Is.EqualTo(24));

        _bar.TurnPage();

        Assert.That(_bar.Page, Is.Zero);
    }

    [TestCase(1, 1)]
    [TestCase(-1, 0)]
    [TestCase(2, 0)]
    public void A_page_change_keeps_the_page_in_the_two_pages(int page, int shownPage)
    {
        _bar.ChangePage(page);

        Assert.That(_bar.Page, Is.EqualTo(shownPage));
    }

    [Test]
    public void A_use_arms_the_skill_of_the_slot_and_a_second_use_of_the_same_slot_cancels_it()
    {
        _bar.Load(PlayerId, [FightSkill(BreakArmor), FightSkill(BreakArmor)]);

        _bar.Use(0);

        Assert.That(_usedSkills, Is.EqualTo(new[] { BreakArmor }));
        Assert.That(_armedSkill.Skill?.Id, Is.EqualTo(BreakArmor));
        Assert.That(_bar.ArmedSlot, Is.EqualTo(0));

        _bar.Use(1);

        Assert.That(_armedSkill.Skill?.Id, Is.EqualTo(BreakArmor));
        Assert.That(_bar.ArmedSlot, Is.EqualTo(1));

        _bar.Use(1);

        Assert.That(_armedSkill.Skill, Is.Null);
        Assert.That(_bar.ArmedSlot, Is.Null);
        Assert.That(_usedSkills, Is.EqualTo(new[] { BreakArmor, BreakArmor }));
    }

    [Test]
    public void A_use_of_an_empty_slot_or_a_skill_that_left_the_skill_bag_uses_nothing()
    {
        _bar.Load(PlayerId, [HotbarSlot.Empty, FightSkill(HeavyStrike)]);
        _skillBag.Change(new SkillBagChangedEvent(PlayerId, SkillBagSyncType.Modify, 25,
            [new BagSkill(HeavyStrike, true, 0, 0, 0, 0, 0f, CastArea.None)]));

        _bar.Use(0);
        _bar.Use(1);

        Assert.That(_usedSkills, Is.Empty);
        Assert.That(_usedItems, Is.Empty);
        Assert.That(_bar.FindSkill(1), Is.Null);
    }

    [Test]
    public void A_bag_item_put_on_a_slot_takes_its_bag_cell_and_an_empty_bag_cell_is_refused()
    {
        _bar.Load(PlayerId, [FightSkill(HeavyStrike)]);

        Assert.That(_bar.PutItem(0, PotionCell), Is.True);
        Assert.That(_bar.PutItem(1, PotionCell), Is.True);
        Assert.That(_bar.PutItem(2, 8), Is.False);
        Assert.That(_bar.PutItem(3, 48), Is.False);
        Assert.That(_bar.PutItem(0, PotionCell), Is.True);

        Assert.That(_bar.Slots.Take(4), Is.EqualTo(new[]
        {
            ItemAt(PotionCell), ItemAt(PotionCell), HotbarSlot.Empty, HotbarSlot.Empty,
        }));
        Assert.That(SentSlots(), Is.EqualTo(new[]
        {
            new SentSlot(0, ItemAt(PotionCell)), new SentSlot(1, ItemAt(PotionCell)),
        }));
        Assert.That(_inventory.Bag[PotionCell], Is.EqualTo(Potion));
    }

    [Test]
    public void A_use_of_an_item_slot_uses_its_bag_cell_and_a_second_slot_use_asks_for_the_second_slot()
    {
        _bar.Load(PlayerId, [ItemAt(PotionCell)]);

        _bar.Use(0);
        _bar.Use(0, isSecondSlot: true);

        Assert.That(_usedItems, Is.EqualTo(new[] { new UsedItem(PotionCell, false), new UsedItem(PotionCell, true) }));
        Assert.That(_usedSkills, Is.Empty);
    }

    [Test]
    public void An_armed_skill_that_changes_or_ends_elsewhere_leaves_its_slot()
    {
        _bar.Load(PlayerId, [FightSkill(BreakArmor)]);
        _bar.Use(0);

        _armedSkill.Arm(_skills[HeavyStrike]);

        Assert.That(_bar.ArmedSlot, Is.Null);

        _bar.Use(0);
        _armedSkill.Cancel();

        Assert.That(_bar.ArmedSlot, Is.Null);
    }

    [Test]
    public void A_drag_from_the_slot_of_the_armed_skill_cancels_it_and_a_drag_from_a_different_slot_does_not()
    {
        _bar.Load(PlayerId, [FightSkill(BreakArmor), FightSkill(HeavyStrike)]);
        _bar.Use(0);

        _bar.StartDrag(1);

        Assert.That(_armedSkill.Skill?.Id, Is.EqualTo(BreakArmor));

        _bar.StartDrag(0);

        Assert.That(_armedSkill.Skill, Is.Null);
        Assert.That(_bar.ArmedSlot, Is.Null);
    }

    [Test]
    public void An_item_slot_follows_its_item_to_an_empty_bag_cell_with_one_packet()
    {
        BuildBar(new BagSlot(2, Potion), new BagSlot(3, Rum));
        _bar.Load(PlayerId, [ItemAt(2), ItemAt(3)]);

        ChangeBag(BagSyncType.Switch, new BagSlot(2, null), new BagSlot(9, Potion));

        Assert.That(_bar.Slots.Take(2), Is.EqualTo(new[] { ItemAt(9), ItemAt(3) }));
        Assert.That(SentSlots(), Is.EqualTo(new[] { new SentSlot(0, ItemAt(9)) }));
    }

    [Test]
    public void Two_item_slots_change_their_cells_when_their_items_swap()
    {
        BuildBar(new BagSlot(2, Potion), new BagSlot(3, Rum));
        _bar.Load(PlayerId, [ItemAt(2), ItemAt(3)]);

        ChangeBag(BagSyncType.Switch, new BagSlot(2, Rum), new BagSlot(3, Potion));

        Assert.That(_bar.Slots.Take(2), Is.EqualTo(new[] { ItemAt(3), ItemAt(2) }));
        Assert.That(SentSlots(), Is.EqualTo(new[] { new SentSlot(0, ItemAt(3)), new SentSlot(1, ItemAt(2)) }));
    }

    [Test]
    public void After_a_merge_all_the_slots_of_the_two_stacks_point_to_the_merged_stack()
    {
        BuildBar(new BagSlot(2, Potion with { Count = 4 }), new BagSlot(5, Potion));
        _bar.Load(PlayerId, [ItemAt(2), ItemAt(5), ItemAt(2)]);

        ChangeBag(BagSyncType.Switch, new BagSlot(2, null), new BagSlot(5, Potion with { Count = 14 }));

        Assert.That(_bar.Slots.Take(3), Is.All.EqualTo(ItemAt(5)));
        Assert.That(SentSlots(), Is.EqualTo(new[] { new SentSlot(0, ItemAt(5)), new SentSlot(2, ItemAt(5)) }));
    }

    [Test]
    public void A_split_or_a_use_that_leaves_items_in_the_stack_keeps_its_slots_with_no_packet()
    {
        BuildBar(new BagSlot(2, Potion));
        _bar.Load(PlayerId, [ItemAt(2)]);

        ChangeBag(BagSyncType.Switch, new BagSlot(2, Potion with { Count = 6 }),
            new BagSlot(8, Potion with { Count = 4 }));
        ChangeBag(BagSyncType.System, new BagSlot(2, Potion with { Count = 5 }));

        Assert.That(_bar.Slots[0], Is.EqualTo(ItemAt(2)));
        Assert.That(_sent, Is.Empty);
    }

    [TestCase(BagSyncType.System)]
    [TestCase(BagSyncType.ToNpc)]
    public void A_stack_that_runs_out_moves_its_slots_to_the_stack_of_the_item_in_the_lowest_bag_cell(
        BagSyncType syncType)
    {
        BuildBar(new BagSlot(1, Rum), new BagSlot(4, Potion), new BagSlot(6, Potion with { Count = 1 }),
            new BagSlot(9, Potion));
        _bar.Load(PlayerId, [ItemAt(6), ItemAt(1), ItemAt(6)]);

        ChangeBag(syncType, new BagSlot(6, null));

        Assert.That(_bar.Slots.Take(3), Is.EqualTo(new[] { ItemAt(4), ItemAt(1), ItemAt(4) }));
        Assert.That(SentSlots(), Is.EqualTo(new[] { new SentSlot(0, ItemAt(4)), new SentSlot(2, ItemAt(4)) }));
    }

    [Test]
    public void The_last_stack_that_runs_out_clears_its_slots_with_a_type_0_packet_for_each()
    {
        BuildBar(new BagSlot(1, Rum), new BagSlot(6, Potion with { Count = 1 }));
        _bar.Load(PlayerId, [ItemAt(6), ItemAt(1), ItemAt(6)]);

        ChangeBag(BagSyncType.System, new BagSlot(6, null));

        Assert.That(_bar.Slots.Take(3), Is.EqualTo(new[] { HotbarSlot.Empty, ItemAt(1), HotbarSlot.Empty }));
        Assert.That(SentSlots(), Is.EqualTo(new[] { Cleared(0), Cleared(2) }));
        Assert.That(_bar.FindItem(0), Is.Null);
    }

    [TestCase(BagSyncType.Throw)]
    [TestCase(BagSyncType.FromNpc)]
    [TestCase(BagSyncType.Trade)]
    [TestCase(BagSyncType.Bank)]
    public void An_item_that_leaves_the_bag_in_another_way_clears_all_its_slots_also_with_a_second_stack(
        BagSyncType syncType)
    {
        BuildBar(new BagSlot(4, Potion), new BagSlot(6, Potion));
        _bar.Load(PlayerId, [ItemAt(6), ItemAt(4), ItemAt(6)]);

        ChangeBag(syncType, new BagSlot(6, null));

        Assert.That(_bar.Slots.Take(3), Is.EqualTo(new[] { HotbarSlot.Empty, ItemAt(4), HotbarSlot.Empty }));
        Assert.That(SentSlots(), Is.EqualTo(new[] { Cleared(0), Cleared(2) }));
    }

    [Test]
    public void An_equip_from_the_bar_that_puts_the_old_item_into_the_same_cell_keeps_the_slot_with_no_packet()
    {
        BuildBar(new BagSlot(3, Sword));
        _bar.Load(PlayerId, [ItemAt(3)]);

        _bar.Use(0);
        ChangeBag(BagSyncType.Equip, new BagSlot(3, OldSword));

        Assert.That(_bar.Slots[0], Is.EqualTo(ItemAt(3)));
        Assert.That(_bar.FindItem(0)?.Name, Is.EqualTo("Old Sword"));
        Assert.That(_sent, Is.Empty);
    }

    [Test]
    public void An_equip_from_the_bag_window_that_puts_the_old_item_into_the_same_cell_clears_the_slot()
    {
        BuildBar(new BagSlot(3, Sword));
        _bar.Load(PlayerId, [ItemAt(3), ItemAt(3)]);

        _bar.Use(1);
        ChangeBag(BagSyncType.Pick, new BagSlot(8, Potion));
        ChangeBag(BagSyncType.Equip, new BagSlot(3, OldSword));

        Assert.That(_bar.Slots.Take(2), Is.All.EqualTo(HotbarSlot.Empty));
        Assert.That(SentSlots(), Is.EqualTo(new[] { Cleared(0), Cleared(1) }));
    }

    [Test]
    public void An_equip_from_the_bar_that_puts_no_item_into_the_same_cell_clears_the_slot()
    {
        BuildBar(new BagSlot(3, Sword), new BagSlot(5, Sword));
        _bar.Load(PlayerId, [ItemAt(3), ItemAt(5)]);

        _bar.Use(0);
        ChangeBag(BagSyncType.Equip, new BagSlot(3, null), new BagSlot(0, OldSword));
        _bar.Use(1);
        ChangeBag(BagSyncType.Equip, new BagSlot(5, null));

        Assert.That(_bar.Slots.Take(2), Is.All.EqualTo(HotbarSlot.Empty));
        Assert.That(SentSlots(), Is.EqualTo(new[] { Cleared(0), Cleared(1) }));
    }

    [Test]
    public void The_count_of_an_item_slot_is_the_total_of_its_item_in_the_bag_and_each_bag_change_is_told()
    {
        BuildBar(new BagSlot(2, Potion), new BagSlot(5, Potion with { Count = 4 }), new BagSlot(6, Rum),
            new BagSlot(7, Sword));
        _bar.Load(PlayerId, [ItemAt(5), ItemAt(6), ItemAt(7), FightSkill(BreakArmor)]);
        var changes = 0;
        _bar.Changed += () => changes++;

        Assert.That(Enumerable.Range(0, 5).Select(_bar.CountItem), Is.EqualTo(new[] { 14, 5, 1, 0, 0 }));

        ChangeBag(BagSyncType.System, new BagSlot(2, Potion with { Count = 9 }));

        Assert.That(_bar.CountItem(0), Is.EqualTo(13));
        Assert.That(changes, Is.EqualTo(1));
    }

    [Test]
    public void A_bag_sort_sends_the_changed_slots_one_time_after_the_last_move_echo()
    {
        BuildBar(new BagSlot(0, Rum), new BagSlot(1, Elixir), new BagSlot(2, Potion), new BagSlot(3, Tea));
        _bar.Load(PlayerId, [ItemAt(0), ItemAt(2), ItemAt(1), ItemAt(3)]);

        _inventory.SortBag(BagSortKey.Name, Items);
        ChangeBag(BagSyncType.Switch, new BagSlot(1, Rum), new BagSlot(0, Elixir));

        Assert.That(_bar.Slots.Take(4), Is.EqualTo(new[] { ItemAt(1), ItemAt(2), ItemAt(0), ItemAt(3) }));
        Assert.That(_sent, Is.Empty);

        ChangeBag(BagSyncType.Switch, new BagSlot(2, Rum), new BagSlot(1, Potion));

        Assert.That(_inventory.IsSortingBag, Is.False);
        Assert.That(_bar.Slots.Take(4), Is.EqualTo(new[] { ItemAt(2), ItemAt(1), ItemAt(0), ItemAt(3) }));
        Assert.That(SentSlots(), Is.EqualTo(new[]
        {
            new SentSlot(0, ItemAt(2)), new SentSlot(1, ItemAt(1)), new SentSlot(2, ItemAt(0)),
        }));
    }

    [Test]
    public void The_cooldown_of_a_slot_is_the_skill_clock_of_its_skill_or_the_bag_cell_cooldown_of_its_item()
    {
        BuildBar(new BagSlot(2, Potion), new BagSlot(3, Grenade), new BagSlot(4, Rum));
        _bar.Load(PlayerId, [ItemAt(2), ItemAt(3), ItemAt(4), FightSkill(BreakArmor)]);

        _inventory.UseBagItem(2, Items, Now);
        _skillBag.CooldownClock.Start(Fishing, 20f, Now);
        _skillBag.CooldownClock.Start(BreakArmor, 10f, Now);

        Assert.That(Enumerable.Range(0, 5).Select(index => _bar.MeasureCooldown(index, Now.AddSeconds(5))),
            Is.EqualTo(new[] { 0.5f, 0.75f, 0f, 0.5f, 0f }));
    }

    [Test]
    public void A_toggle_skill_slot_is_toggled_while_the_state_list_holds_its_state_also_for_replicate()
    {
        var states = new SkillStateList(States);
        _bar.Load(PlayerId, [FightSkill(Stealth), FightSkill(Replicate), FightSkill(BreakArmor), ItemAt(PotionCell)]);

        Assert.That(Enumerable.Range(0, 4).Select(index => _bar.IsToggled(index, states)), Is.All.False);

        states.Change([new CharacterSkillState(StealthState, 1)], SkillStateListType.Hit, Now);

        Assert.That(Enumerable.Range(0, 4).Select(index => _bar.IsToggled(index, states)),
            Is.EqualTo(new[] { true, true, false, false }));
    }

    [Test]
    public void An_item_slot_is_toggled_while_the_same_item_is_charged_in_its_equipment_slot()
    {
        var equipment = new BagItem?[34];
        var states = new SkillStateList(States);
        equipment[(int)EquipmentSlot.Ring1] = ThunderCoral;
        BuildBar(equipment, new BagSlot(2, ThunderCoral), new BagSlot(3, Potion));
        _bar.Load(PlayerId, [ItemAt(2), ItemAt(3)]);

        Assert.That(_bar.IsToggled(0, states), Is.False);

        states.Change([new CharacterSkillState(ThunderstormState, 1)], SkillStateListType.Full, Now);

        Assert.That(_bar.IsToggled(0, states), Is.True);
        Assert.That(_bar.IsToggled(1, states), Is.False);
    }

    [Test]
    public void A_bag_sort_that_stops_early_sends_the_changed_slots_at_the_stop()
    {
        BuildBar(new BagSlot(0, Rum), new BagSlot(1, Elixir), new BagSlot(2, Potion), new BagSlot(3, Tea));
        _bar.Load(PlayerId, [ItemAt(0), ItemAt(2), ItemAt(1), ItemAt(3)]);

        _inventory.SortBag(BagSortKey.Name, Items);
        ChangeBag(BagSyncType.Switch, new BagSlot(1, Rum), new BagSlot(0, Elixir));
        _inventory.FailItemAction();
        _bar.SendChangedSlots();

        Assert.That(SentSlots(), Is.EqualTo(new[] { new SentSlot(0, ItemAt(1)), new SentSlot(2, ItemAt(0)) }));
    }

    [Test]
    public void Each_change_is_told()
    {
        var changes = 0;
        _bar.Changed += () => changes++;

        _bar.Load(PlayerId, []);
        _bar.PutSkill(0, BreakArmor);
        _bar.Move(0, 1);
        _bar.Clear(1);
        _bar.TurnPage();

        Assert.That(changes, Is.EqualTo(5));
    }

    private void ArmSkill(int skillId)
    {
        _usedSkills.Add(skillId);
        _armedSkill.Arm(_skills[skillId]);
    }

    private IEnumerable<SentSlot> SentSlots()
    {
        return _sent.OfType<SetHotbarSlotCommand>().Select(command => new SentSlot(command.Index, command.Slot));
    }

    private static SentSlot Cleared(int index)
    {
        return new SentSlot(index, HotbarSlot.Empty);
    }

    private static HotbarSlot FightSkill(int skillId)
    {
        return new HotbarSlot(HotbarSlotType.FightSkill, skillId);
    }

    private static SkillEntry Skill(int id, SkillCategory category, SkillType type = SkillType.Active)
    {
        return new SkillEntry
        {
            Id = id, Name = $"Skill {id}", Category = category, Type = type,
            Target = new SkillTarget { Type = SkillTargetType.Enemy, Distance = 6f },
        };
    }

    private static SkillEntry ToggleSkill(int id)
    {
        var skill = Skill(id, SkillCategory.Fight);

        skill.Cast = new SkillCast { ToggleStateId = StealthState };

        return skill;
    }

    private void BuildBar(params BagSlot[] bag)
    {
        BuildBar(new BagItem?[34], bag);
    }

    private void BuildBar(BagItem?[] equipment, params BagSlot[] bag)
    {
        _inventory = BuildInventory(equipment, bag);
        _bar = new Hotbar(_skills, _skillBag, _armedSkill, ArmSkill, Items, _inventory,
            (cell, isSecondSlot) => _usedItems.Add(new UsedItem(cell, isSecondSlot)), _sent.Add);
    }

    private void ChangeBag(BagSyncType syncType, params BagSlot[] slots)
    {
        _inventory.ChangeBag(new BagChangedEvent(PlayerId, new BagSync(null, slots) { Type = syncType }));
        _bar.FollowBag(syncType);
    }

    private static HotbarSlot ItemAt(int cell)
    {
        return new HotbarSlot(HotbarSlotType.Item, cell);
    }

    private static CharacterInventory BuildInventory(BagItem?[] equipment, params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "T1");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player,
            new BagSync(24, slots), false, equipment, [], PlayerId));
    }

    private static BagItem BuildItem(int itemId, int count = 1)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private record SentSlot(int Index, HotbarSlot Slot);

    private record UsedItem(int Cell, bool IsSecondSlot);
}
