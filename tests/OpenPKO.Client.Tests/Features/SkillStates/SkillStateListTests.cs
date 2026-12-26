using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.SkillStates;

public class SkillStateListTests
{
    private const int Stealth = 43;

    private const int Stun = 45;

    private const int EnergyShield = 83;

    private const int Thunderstorm = 9;

    private const int Unknown = 250;

    private const int ThunderCoral = 498;

    private const int SilverRing = 1_100;

    private static readonly DateTime Start = new(2026, 11, 6, 12, 0, 0, DateTimeKind.Utc);

    private SkillStateList _list;

    private List<SkillStateChange> _changes;

    [SetUp]
    public void CreateList()
    {
        _list = new SkillStateList(new SkillStateTable([
            new SkillStateEntry { Id = Stealth, Name = "Stealth" },
            new SkillStateEntry { Id = Stun, Name = "Stun" },
            new SkillStateEntry { Id = EnergyShield, Name = "Energy Shield" },
            new SkillStateEntry
            {
                Id = Thunderstorm, Name = "Thunderstorm", ChargedEquipSlot = (int)EquipmentSlot.Ring1,
            },
        ]));
        _changes = [];
        _list.Changed += _changes.Add;
    }

    [Test]
    public void A_full_list_replaces_the_whole_list_with_its_levels_and_times()
    {
        _list.Change([Timed(Stealth, 1, 30), Untimed(Stun, 2)], SkillStateListType.Full, Start);

        _list.Change([Untimed(EnergyShield, 3), Timed(Stun, 4, 5)], SkillStateListType.Full, Start);

        Assert.That(Listed(), Is.EqualTo(new[]
        {
            new ListedState(EnergyShield, 3, null), new ListedState(Stun, 4, TimeSpan.FromSeconds(5)),
        }));
    }

    [Test]
    public void A_hit_block_replaces_the_whole_list()
    {
        _list.Change([Timed(Stealth, 1, 30), Untimed(Stun, 2)], SkillStateListType.Full, Start);

        _list.Change([Untimed(EnergyShield, 1)], SkillStateListType.Hit, Start);

        Assert.That(_list.States.Select(state => state.Id), Is.EqualTo(new[] { EnergyShield }));
    }

    [Test]
    public void A_cast_block_adds_and_changes_its_states_and_removes_nothing()
    {
        _list.Change([Timed(Stealth, 1, 30), Untimed(Stun, 2)], SkillStateListType.Full, Start);

        _list.Change([Untimed(Stun, 5), Untimed(EnergyShield, 1)], SkillStateListType.Cast, Start);

        Assert.That(_list.States.Select(state => (state.Id, state.Level)),
            Is.EqualTo(new[] { (Stealth, 1), (Stun, 5), (EnergyShield, 1) }));
    }

    [TestCase(SkillStateListType.Hit)]
    [TestCase(SkillStateListType.Cast)]
    public void A_block_keeps_the_time_of_a_known_state_from_the_last_full_list(SkillStateListType type)
    {
        _list.Change([Timed(Stealth, 1, 30)], SkillStateListType.Full, Start);

        _list.Change([Untimed(Stealth, 2)], type, Start.AddSeconds(10));

        Assert.That(_list.Find(Stealth)!.Level, Is.EqualTo(2));
        Assert.That(_list.Find(Stealth)!.MeasureTimeLeft(Start.AddSeconds(10)), Is.EqualTo(TimeSpan.FromSeconds(20)));
    }

    [Test]
    public void The_fill_counts_from_the_duration_of_the_full_list_and_a_block_keeps_it()
    {
        _list.Change([new CharacterSkillState(Stealth, 1, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(30))],
            SkillStateListType.Full, Start);

        Assert.That(_list.Find(Stealth)!.MeasureFill(Start), Is.EqualTo(1f / 3f).Within(0.0001f));

        _list.Change([Untimed(Stealth, 2)], SkillStateListType.Hit, Start.AddSeconds(5));

        Assert.That(_list.Find(Stealth)!.MeasureFill(Start.AddSeconds(5)), Is.EqualTo(0.5f).Within(0.0001f));
    }

    [TestCase(SkillStateListType.Hit)]
    [TestCase(SkillStateListType.Cast)]
    public void A_block_gives_a_new_state_no_time_until_the_next_full_list(SkillStateListType type)
    {
        _list.Change([Untimed(Stealth, 1)], type, Start);

        Assert.That(_list.Find(Stealth)!.MeasureTimeLeft(Start), Is.Null);

        _list.Change([Timed(Stealth, 1, 30)], SkillStateListType.Full, Start.AddSeconds(1));

        Assert.That(_list.Find(Stealth)!.MeasureTimeLeft(Start.AddSeconds(1)), Is.EqualTo(TimeSpan.FromSeconds(30)));
    }

    [TestCase(SkillStateListType.Hit)]
    [TestCase(SkillStateListType.Cast)]
    public void A_full_list_that_gives_a_block_state_its_time_gives_an_event_with_the_kept_state(
        SkillStateListType type)
    {
        _list.Change([Untimed(Stealth, 1)], type, Start);
        _changes.Clear();

        _list.Change([Timed(Stealth, 1, 30)], SkillStateListType.Full, Start.AddSeconds(1));

        Assert.That(_changes.Single().Kept.Single().MeasureTimeLeft(Start.AddSeconds(1)),
            Is.EqualTo(TimeSpan.FromSeconds(30)));
    }

    [Test]
    public void A_full_list_that_starts_the_time_of_a_state_again_gives_an_event()
    {
        _list.Change([Timed(Stealth, 1, 30)], SkillStateListType.Full, Start);
        _changes.Clear();

        _list.Change([Timed(Stealth, 1, 30)], SkillStateListType.Full, Start.AddSeconds(10));

        Assert.That(_changes, Has.Count.EqualTo(1));
    }

    [TestCase(SkillStateListType.Hit)]
    [TestCase(SkillStateListType.Cast)]
    public void A_block_with_no_states_changes_nothing(SkillStateListType type)
    {
        _list.Change([Timed(Stealth, 1, 30)], SkillStateListType.Full, Start);
        _changes.Clear();

        _list.Change([], type, Start);

        Assert.That(_list.States.Select(state => state.Id), Is.EqualTo(new[] { Stealth }));
        Assert.That(_changes, Is.Empty);
    }

    [Test]
    public void A_full_list_with_no_states_clears_the_list()
    {
        _list.Change([Timed(Stealth, 1, 30)], SkillStateListType.Full, Start);

        _list.Change([], SkillStateListType.Full, Start);

        Assert.That(_list.States, Is.Empty);
    }

    [Test]
    public void A_change_gives_one_event_with_the_added_the_removed_and_the_kept_states()
    {
        _list.Change([Timed(Stealth, 1, 30), Untimed(Stun, 2)], SkillStateListType.Full, Start);
        _changes.Clear();

        _list.Change([Untimed(Stun, 3), Untimed(EnergyShield, 1)], SkillStateListType.Full, Start);

        var change = _changes.Single();
        Assert.That(change.Added.Select(state => state.Id), Is.EqualTo(new[] { EnergyShield }));
        Assert.That(change.Removed.Select(state => state.Id), Is.EqualTo(new[] { Stealth }));
        Assert.That(change.Kept.Select(state => (state.Id, state.Level)), Is.EqualTo(new[] { (Stun, 3) }));
    }

    [Test]
    public void A_list_with_the_same_states_and_levels_gives_no_event()
    {
        _list.Change([Timed(Stealth, 1, 30)], SkillStateListType.Full, Start);
        _changes.Clear();

        _list.Change([Timed(Stealth, 1, 29)], SkillStateListType.Full, Start.AddSeconds(1));
        _list.Change([Untimed(Stealth, 1)], SkillStateListType.Hit, Start.AddSeconds(1));

        Assert.That(_changes, Is.Empty);
        Assert.That(_list.Find(Stealth)!.MeasureTimeLeft(Start.AddSeconds(2)), Is.EqualTo(TimeSpan.FromSeconds(28)));
    }

    [Test]
    public void A_state_with_no_row_in_the_state_table_or_with_level_0_is_dropped()
    {
        _list.Change([Untimed(Unknown, 1), Untimed(Stun, 0), Untimed(Stealth, 1)], SkillStateListType.Full, Start);

        Assert.That(_list.States.Select(state => state.Id), Is.EqualTo(new[] { Stealth }));
    }

    [Test]
    public void The_time_left_counts_down_from_the_time_of_the_list_and_stops_at_0()
    {
        _list.Change([Timed(Stealth, 1, 30), Untimed(EnergyShield, 1)], SkillStateListType.Full, Start);

        var stealth = _list.Find(Stealth)!;

        Assert.That(stealth.MeasureTimeLeft(Start.AddSeconds(12.5)), Is.EqualTo(TimeSpan.FromSeconds(17.5)));
        Assert.That(stealth.MeasureTimeLeft(Start.AddSeconds(31)), Is.EqualTo(TimeSpan.Zero));
        Assert.That(stealth.TimeLeft, Is.EqualTo(TimeSpan.FromSeconds(30)));
        Assert.That(_list.Find(EnergyShield)!.MeasureTimeLeft(Start.AddSeconds(31)), Is.Null);
    }

    [Test]
    public void A_clear_removes_all_states_with_one_event()
    {
        _list.Change([Timed(Stealth, 1, 30), Untimed(Stun, 2)], SkillStateListType.Full, Start);
        _changes.Clear();

        _list.Clear();
        _list.Clear();

        Assert.That(_list.States, Is.Empty);
        Assert.That(_changes.Single().Removed.Select(state => state.Id), Is.EqualTo(new[] { Stealth, Stun }));
    }

    [Test]
    public void A_toggle_skill_has_its_state_while_the_list_holds_the_state()
    {
        var stealth = new SkillEntry { Id = 123, Cast = new SkillCast { ToggleStateId = Stealth } };
        var replicate = new SkillEntry { Id = 244, Cast = new SkillCast { ToggleStateId = Stealth } };
        var energyShield = new SkillEntry { Id = 106, Cast = new SkillCast { ToggleStateId = EnergyShield } };

        Assert.That(_list.HasToggleState(stealth), Is.False);

        _list.Change([Timed(Stealth, 1, 21)], SkillStateListType.Full, Start);

        Assert.That(_list.HasToggleState(stealth), Is.True);
        Assert.That(_list.HasToggleState(replicate), Is.True);
        Assert.That(_list.HasToggleState(energyShield), Is.False);

        _list.Change([], SkillStateListType.Full, Start);

        Assert.That(_list.HasToggleState(stealth), Is.False);
    }

    [Test]
    public void A_skill_with_no_toggle_state_never_has_a_toggle_state()
    {
        _list.Change([Timed(Stealth, 1, 21)], SkillStateListType.Full, Start);

        Assert.That(_list.HasToggleState(new SkillEntry { Id = 61 }), Is.False);
    }

    [Test]
    public void A_toggle_skill_has_its_state_also_while_a_state_stops_the_walk_and_the_skills()
    {
        var list = new SkillStateList(new SkillStateTable([
            new SkillStateEntry { Id = Stealth, Name = "Stealth" },
            new SkillStateEntry
            {
                Id = Stun, Name = "Stun",
                Restrictions = [StateRestriction.Move, StateRestriction.Attack, StateRestriction.Skill],
            },
        ]));
        var stealth = new SkillEntry { Id = 123, Cast = new SkillCast { ToggleStateId = Stealth } };

        list.Change([Timed(Stealth, 1, 21), Timed(Stun, 1, 3)], SkillStateListType.Full, Start);

        Assert.That(new StateRestrictions(list).CanUseSkills, Is.False);
        Assert.That(list.HasToggleState(stealth), Is.True);
    }

    [Test]
    public void A_charge_state_charges_its_equipment_slot_only_while_the_slot_holds_a_coral()
    {
        var items = new ItemTable([
            new ItemEntry { Id = ThunderCoral, Name = "Novice Thunder Coral", TypeId = 29 },
            new ItemEntry { Id = SilverRing, Name = "Silver Ring", TypeId = 26 },
        ]);
        var equipment = new BagItem?[34];

        equipment[(int)EquipmentSlot.Ring1] = BuildItem(ThunderCoral);

        Assert.That(_list.FindChargedSlots(equipment, items), Is.Empty);

        _list.Change([Untimed(Thunderstorm, 1)], SkillStateListType.Full, Start);

        Assert.That(_list.FindChargedSlots(equipment, items), Is.EqualTo(new[] { EquipmentSlot.Ring1 }));

        equipment[(int)EquipmentSlot.Ring1] = BuildItem(SilverRing);

        Assert.That(_list.FindChargedSlots(equipment, items), Is.Empty);

        equipment[(int)EquipmentSlot.Ring1] = null;

        Assert.That(_list.FindChargedSlots(equipment, items), Is.Empty);
    }

    private IEnumerable<ListedState> Listed()
    {
        return _list.States.Select(state => new ListedState(state.Id, state.Level, state.TimeLeft));
    }

    private static CharacterSkillState Timed(int id, int level, double seconds)
    {
        return new CharacterSkillState(id, level, TimeSpan.FromSeconds(seconds));
    }

    private static CharacterSkillState Untimed(int id, int level)
    {
        return new CharacterSkillState(id, level);
    }

    private static BagItem BuildItem(int itemId)
    {
        return new BagItem(itemId, 0, 1, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private record ListedState(int Id, int Level, TimeSpan? TimeLeft);
}
