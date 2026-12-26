using System;
using NUnit.Framework;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.SkillStates;

public class StateRestrictionsTests
{
    private const int Stun = 45;

    private const int SkillForbidden = 26;

    private const int AttackForbidden = 65;

    private const int WaterMine = 16;

    private const int Trade = 85;

    private static readonly DateTime Start = new(2026, 11, 6, 12, 0, 0, DateTimeKind.Utc);

    private SkillStateList _list = null!;

    private StateRestrictions _restrictions = null!;

    [SetUp]
    public void CreateRestrictions()
    {
        _list = new SkillStateList(new SkillStateTable([
            new SkillStateEntry
            {
                Id = Stun, Name = "Shadow Slash",
                Restrictions =
                [
                    StateRestriction.Move, StateRestriction.Attack, StateRestriction.Skill, StateRestriction.Trade,
                    StateRestriction.UseItem,
                ],
            },
            new SkillStateEntry
            {
                Id = SkillForbidden, Name = "Skill Forbidden", Restrictions = [StateRestriction.Skill],
            },
            new SkillStateEntry
            {
                Id = AttackForbidden, Name = "Attack forbidden", Restrictions = [StateRestriction.Attack],
            },
            new SkillStateEntry
            {
                Id = WaterMine, Name = "Water Mine Self Destruct", Restrictions = [StateRestriction.Move],
            },
            new SkillStateEntry
            {
                Id = Trade, Name = "Trade Status",
                Restrictions =
                [
                    StateRestriction.Trade, StateRestriction.ItemTarget, StateRestriction.SkillTarget,
                    StateRestriction.ItemOperations, StateRestriction.NpcDialog,
                ],
            },
        ]));
        _restrictions = new StateRestrictions(_list);
    }

    [Test]
    public void An_empty_state_list_stops_nothing()
    {
        AssertAllowed(walk: true, attack: true, skill: true, itemUse: true);
    }

    [Test]
    public void A_stun_stops_the_walk_the_attack_the_skill_and_the_item_use()
    {
        Change(Stun);

        AssertAllowed(walk: false, attack: false, skill: false, itemUse: false);
    }

    [Test]
    public void An_action_is_stopped_when_any_state_in_the_list_has_its_restriction()
    {
        Change(SkillForbidden);

        AssertAllowed(walk: true, attack: true, skill: false, itemUse: true);

        Change(SkillForbidden, AttackForbidden, WaterMine);

        AssertAllowed(walk: false, attack: false, skill: false, itemUse: true);
    }

    [Test]
    public void The_server_only_restrictions_stop_nothing_in_the_client()
    {
        Change(Trade);

        AssertAllowed(walk: true, attack: true, skill: true, itemUse: true);
    }

    [Test]
    public void The_restrictions_follow_the_state_list_when_a_state_goes()
    {
        Change(Stun);
        Change();

        AssertAllowed(walk: true, attack: true, skill: true, itemUse: true);
    }

    private void Change(params int[] ids)
    {
        _list.Change(Array.ConvertAll(ids, id => new CharacterSkillState(id, 1)), SkillStateListType.Full, Start);
    }

    private void AssertAllowed(bool walk, bool attack, bool skill, bool itemUse)
    {
        Assert.That(new AllowedActions(_restrictions.CanWalk, _restrictions.CanAttack, _restrictions.CanUseSkills,
            _restrictions.CanUseItems), Is.EqualTo(new AllowedActions(walk, attack, skill, itemUse)));
    }

    private record AllowedActions(bool Walk, bool Attack, bool Skill, bool ItemUse);
}
