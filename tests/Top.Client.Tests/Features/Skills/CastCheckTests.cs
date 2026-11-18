using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Top.Client.Features.SkillStates;
using Top.Client.Features.Skills;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Client.UI.Localization;
using Top.Contracts;
using Top.Contracts.Tables.Skills;

namespace Top.Client.Tests.Features.Skills;

public class CastCheckTests
{
    private const int SkillId = 213;

    private const string SkillName = "Tornado";

    private const uint CasterId = 1;

    private const uint OtherId = 2;

    private const uint TeamLeaderId = 1;

    private const int CasterMana = 20;

    private const int ConchEnergy = 10;

    private const string CooldownKey = "test.cooldown";

    private const int ItemSkillId = 329;

    private const float ItemSkillCooldown = 10f;

    private const int DefaultSkillId = 25;

    private const int Stun = 45;

    private const int SkillForbidden = 26;

    private const int AttackForbidden = 65;

    private const int SideId = 2;

    private const int GuildId = 7;

    private BagItem?[] _equipment = null!;

    private SkillBag _skillBag = null!;

    private CastRefusal? _cooldown;

    private SkillStateList _states = null!;

    private CastCheck _castCheck = null!;

    private CharacterState _player = null!;

    [SetUp]
    public void Create()
    {
        _equipment = new BagItem?[34];
        _equipment[(int)EquipmentSlot.Necklace] = Conch(ConchEnergy);
        _skillBag = new SkillBag();
        _cooldown = null;
        _player = Caster();
        _states = new SkillStateList(new SkillStateTable([
            new SkillStateEntry
            {
                Id = Stun, Name = "Shadow Slash",
                Restrictions =
                [
                    StateRestriction.Move, StateRestriction.Attack, StateRestriction.Skill, StateRestriction.UseItem,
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
        ]));
        _castCheck = new CastCheck(_skillBag, _equipment, new HashSet<int> { ItemSkillId },
            new StateRestrictions(_states), () => _player,
            skill => skill.Id is SkillId or ItemSkillId ? _cooldown : null);
    }

    [Test]
    public void The_use_checks_fail_in_the_order_of_the_original_and_each_shows_its_message()
    {
        var skill = Skill(SkillTargetType.Enemy, conchSlot: EquipmentSlot.Necklace);

        _castCheck.IsBankOpen = true;
        Learn(isActive: false, manaCost: CasterMana + 1, energyCost: ConchEnergy + 1);
        _cooldown = new CastRefusal(new LocalizedText(CooldownKey));

        AssertRefusal(_castCheck.CheckArmPress(skill), "skill-check.cannot-use", hasName: false);

        _castCheck.IsBankOpen = false;

        AssertRefusal(_castCheck.CheckArmPress(skill), "skill-check.inactive");

        Learn(isActive: true, manaCost: CasterMana + 1, energyCost: ConchEnergy + 1);

        AssertRefusal(_castCheck.CheckArmPress(skill), "skill-check.no-energy");

        Learn(isActive: true, manaCost: CasterMana + 1, energyCost: ConchEnergy);

        AssertRefusal(_castCheck.CheckArmPress(skill), "skill-check.no-mana");

        Learn(isActive: true, manaCost: CasterMana, energyCost: ConchEnergy);

        AssertRefusal(_castCheck.CheckArmPress(skill), CooldownKey, hasName: false);

        _cooldown = null;

        Assert.That(_castCheck.CheckArmPress(skill), Is.Null);
    }

    [Test]
    public void A_fire_click_checks_the_bank_then_the_state_then_the_active_skill()
    {
        var skill = Skill(SkillTargetType.Enemy);

        Learn(isActive: false, manaCost: 0, energyCost: 0);
        ChangeStates(Stun);
        _castCheck.IsBankOpen = true;

        AssertRefusal(_castCheck.CheckFireClick(skill), "skill-check.cannot-use", hasName: false);

        _castCheck.IsBankOpen = false;

        AssertRefusal(_castCheck.CheckFireClick(skill), "skill-check.skill-stopped", hasName: false);

        ChangeStates();

        AssertRefusal(_castCheck.CheckFireClick(skill), "skill-check.inactive");
    }

    [Test]
    public void An_arm_press_and_an_item_skill_use_while_skill_is_stopped_show_748_before_the_active_check()
    {
        Learn(isActive: false, manaCost: 0, energyCost: 0);
        ChangeStates(SkillForbidden);

        AssertRefusal(_castCheck.CheckArmPress(Skill(SkillTargetType.Enemy)), "skill-check.cannot-use",
            hasName: false);
        AssertRefusal(_castCheck.CheckArmPress(ItemSkill(ItemSkillCooldown)), "skill-check.cannot-use",
            hasName: false);
        AssertRefusal(_castCheck.CheckArmPress(DefaultSkill()), "skill-check.cannot-use",
            hasName: false);

        ChangeStates();

        AssertRefusal(_castCheck.CheckArmPress(Skill(SkillTargetType.Enemy)), "skill-check.inactive");
    }

    [Test]
    public void An_arm_press_while_attack_is_stopped_passes_for_the_default_skill_and_the_other_skills()
    {
        Learn(isActive: true, manaCost: 0, energyCost: 0);
        ChangeStates(AttackForbidden);

        Assert.That(_castCheck.CheckArmPress(DefaultSkill()), Is.Null);
        Assert.That(_castCheck.CheckArmPress(Skill(SkillTargetType.Enemy)), Is.Null);
    }

    [Test]
    public void A_fire_click_while_skill_is_stopped_shows_152_and_the_default_skill_fires()
    {
        Learn(isActive: true, manaCost: 0, energyCost: 0);
        ChangeStates(SkillForbidden);

        AssertRefusal(_castCheck.CheckFireClick(Skill(SkillTargetType.Enemy)), "skill-check.skill-stopped",
            hasName: false);
        Assert.That(_castCheck.CheckFireClick(DefaultSkill()), Is.Null);
        Assert.That(_castCheck.CheckAttackRestriction(), Is.Null);
    }

    [Test]
    public void An_attack_and_a_default_skill_fire_while_attack_is_stopped_show_151_and_other_skills_fire()
    {
        Learn(isActive: true, manaCost: 0, energyCost: 0);
        ChangeStates(AttackForbidden);

        AssertRefusal(_castCheck.CheckAttackRestriction(), "skill-check.attack-stopped", hasName: false);
        AssertRefusal(_castCheck.CheckFireClick(DefaultSkill()), "skill-check.attack-stopped",
            hasName: false);
        Assert.That(_castCheck.CheckFireClick(Skill(SkillTargetType.Enemy)), Is.Null);
    }

    [Test]
    public void The_fire_restriction_checks_the_attack_for_the_default_skill_and_the_skill_for_others()
    {
        Learn(isActive: true, manaCost: 0, energyCost: 0);
        ChangeStates(AttackForbidden);

        AssertRefusal(_castCheck.CheckFireRestriction(DefaultSkill()), "skill-check.attack-stopped",
            hasName: false);
        Assert.That(_castCheck.CheckFireRestriction(Skill(SkillTargetType.Enemy)), Is.Null);

        ChangeStates(SkillForbidden);

        Assert.That(_castCheck.CheckFireRestriction(DefaultSkill()), Is.Null);
        AssertRefusal(_castCheck.CheckFireRestriction(Skill(SkillTargetType.Enemy)), "skill-check.skill-stopped",
            hasName: false);
    }

    [Test]
    public void A_skill_that_is_not_in_the_skill_bag_cannot_be_cast()
    {
        AssertRefusal(_castCheck.CheckArmPress(Skill(SkillTargetType.Enemy)), "skill-check.inactive");
    }

    [Test]
    public void A_skill_that_needs_no_item_in_the_conch_slots_has_no_energy_check()
    {
        Learn(isActive: true, manaCost: 0, energyCost: ConchEnergy + 1);

        Assert.That(_castCheck.CheckArmPress(Skill(SkillTargetType.Enemy)), Is.Null);
    }

    [Test]
    public void The_energy_of_each_needed_conch_slot_adds_up_and_a_missing_conch_gives_none()
    {
        var skill = Skill(SkillTargetType.Enemy, conchSlot: EquipmentSlot.Necklace);
        skill.RequiredEquipment =
        [
            [new EquipmentMatch { Slot = (int)EquipmentSlot.Necklace, TypeId = 29 }],
            [new EquipmentMatch { Slot = (int)EquipmentSlot.Ring1, TypeId = 29 }],
            [new EquipmentMatch { Slot = (int)EquipmentSlot.Ring2, TypeId = 29 }],
        ];
        _equipment[(int)EquipmentSlot.Ring1] = Conch(5);

        Learn(isActive: true, manaCost: 0, energyCost: ConchEnergy + 5);

        Assert.That(_castCheck.CheckArmPress(skill), Is.Null);

        Learn(isActive: true, manaCost: 0, energyCost: ConchEnergy + 6);

        AssertRefusal(_castCheck.CheckArmPress(skill), "skill-check.no-energy");
    }

    [Test]
    public void A_silent_cooldown_refusal_refuses_with_no_message()
    {
        Learn(isActive: true, manaCost: 0, energyCost: 0);
        _cooldown = new CastRefusal(null);

        Assert.That(_castCheck.CheckArmPress(Skill(SkillTargetType.Enemy))?.Text, Is.Null);
        Assert.That(_castCheck.CheckArmPress(Skill(SkillTargetType.Enemy)), Is.Not.Null);
    }

    [Test]
    public void A_skill_item_skill_that_is_not_in_the_skill_bag_passes_the_skill_bag_checks()
    {
        var skill = ItemSkill(ItemSkillCooldown);
        skill.RequiredEquipment = [[new EquipmentMatch { Slot = (int)EquipmentSlot.Necklace, TypeId = 29 }]];
        _equipment[(int)EquipmentSlot.Necklace] = null;
        _player = Caster() with { Mana = 0 };

        Assert.That(_castCheck.CheckArmPress(skill), Is.Null);

        _cooldown = new CastRefusal(new LocalizedText(CooldownKey));

        AssertRefusal(_castCheck.CheckArmPress(skill), CooldownKey, hasName: false);
    }

    [Test]
    public void A_skill_item_skill_in_the_skill_bag_takes_the_skill_bag_checks()
    {
        _skillBag.Change(new SkillBagChangedEvent(CasterId, SkillBagSyncType.Add, 25,
            [new BagSkill(ItemSkillId, true, 1, CasterMana + 1, 0, 0, 0f, CastArea.None)]));

        AssertRefusal(_castCheck.CheckArmPress(ItemSkill(ItemSkillCooldown)), "skill-check.no-mana",
            hasName: false);
    }

    [Test]
    public void The_sp_check_of_a_ship_skill_reads_the_sp_of_the_player_character()
    {
        var skill = Skill(SkillTargetType.Enemy);
        skill.IsShipSkill = true;

        Learn(isActive: true, manaCost: CasterMana, energyCost: 0);

        Assert.That(_castCheck.CheckArmPress(skill), Is.Null);
        Assert.That(_castCheck.CheckFireClick(skill), Is.Null);

        _player = Caster() with { Mana = CasterMana - 1 };

        AssertRefusal(_castCheck.CheckArmPress(skill), "skill-check.no-mana");
        AssertRefusal(_castCheck.CheckFireClick(skill), "skill-check.no-mana");
    }

    [TestCase(false, false, null, TestName = "a land skill on land")]
    [TestCase(true, true, null, TestName = "a ship skill on a ship")]
    [TestCase(true, false, "skill-check.not-on-land", TestName = "a ship skill on land")]
    [TestCase(false, true, "skill-check.not-at-sea", TestName = "a land skill on a ship")]
    public void The_form_check_refuses_a_skill_of_the_other_form(bool isShipSkill, bool isOnShip, string? key)
    {
        var skill = ItemSkill(ItemSkillCooldown);
        skill.IsShipSkill = isShipSkill;

        Assert.That(CastCheck.CheckForm(skill, isOnShip)?.Text?.Key, Is.EqualTo(key));
    }

    [Test]
    public void The_cooldown_of_a_skill_item_skill_is_its_cast_cooldown_and_of_a_skill_its_skill_bag_cooldown()
    {
        _skillBag.Change(new SkillBagChangedEvent(CasterId, SkillBagSyncType.Initial, 25,
        [
            new BagSkill(SkillId, true, 1, 0, 0, 0, 4f, CastArea.None),
            new BagSkill(ItemSkillId, true, 1, 0, 0, 0, 3f, CastArea.None),
        ]));

        Assert.That(_castCheck.FindCooldown(ItemSkill(ItemSkillCooldown)), Is.EqualTo(ItemSkillCooldown));
        Assert.That(_castCheck.FindCooldown(ItemSkill(null)), Is.Null, "a skill item skill with no cast cooldown");
        Assert.That(_castCheck.FindCooldown(Skill(SkillTargetType.Enemy)), Is.EqualTo(4f));

        _skillBag.Clear();

        Assert.That(_castCheck.FindCooldown(Skill(SkillTargetType.Enemy)), Is.Null, "a skill not in the skill bag");
        Assert.That(_castCheck.FindCooldown(ItemSkill(ItemSkillCooldown)), Is.EqualTo(ItemSkillCooldown));
    }

    [TestCase(SkillTargetType.PlayerDead, false, CharacterControlType.Player, false, "skill-check.dead-player-only")]
    [TestCase(SkillTargetType.PlayerDead, false, CharacterControlType.Monster, true, "skill-check.dead-player-only")]
    [TestCase(SkillTargetType.Enemy, false, CharacterControlType.Monster, true, "skill-check.dead-target")]
    [TestCase(SkillTargetType.Self, false, CharacterControlType.Player, true, "skill-check.dead-target")]
    [TestCase(SkillTargetType.Self, true, CharacterControlType.Player, false, "skill-check.self-only")]
    [TestCase(SkillTargetType.Team, true, CharacterControlType.Player, false, "skill-check.party-only")]
    [TestCase(SkillTargetType.Enemy, true, CharacterControlType.MonsterTree, false, "skill-check.wrong-target")]
    [TestCase(SkillTargetType.All, false, CharacterControlType.MonsterDeadShip, false, "skill-check.wrong-target")]
    [TestCase(SkillTargetType.All, true, CharacterControlType.Monster, false, "skill-check.helpful-on-monster")]
    public void A_target_check_fails_with_its_message(SkillTargetType targetType, bool isHelpful,
        CharacterControlType controlType, bool isDead, string key)
    {
        var skill = Skill(targetType, isHelpful);

        AssertRefusal(CastCheck.CheckTarget(skill, Caster(), Character(controlType, isDead)), key);
    }

    [TestCase(CharacterControlType.MonsterTree, SkillTargetType.Tree)]
    [TestCase(CharacterControlType.MonsterMine, SkillTargetType.Mine)]
    [TestCase(CharacterControlType.MonsterFish, SkillTargetType.Fish)]
    [TestCase(CharacterControlType.MonsterDeadShip, SkillTargetType.Salvage)]
    [TestCase(CharacterControlType.MonsterRepairable, SkillTargetType.Repair)]
    [TestCase(CharacterControlType.Monster, null)]
    [TestCase(CharacterControlType.Player, null)]
    [TestCase(CharacterControlType.Npc, null)]
    [TestCase(CharacterControlType.PlayerPet, null)]
    public void A_resource_or_a_building_has_the_life_target_of_its_control_type(CharacterControlType controlType,
        SkillTargetType? lifeTarget)
    {
        Assert.That(CastCheck.FindLifeTarget(controlType), Is.EqualTo(lifeTarget));
    }

    [TestCase(SkillTargetType.Tree, CharacterControlType.MonsterTree)]
    [TestCase(SkillTargetType.Mine, CharacterControlType.MonsterMine)]
    [TestCase(SkillTargetType.Fish, CharacterControlType.MonsterFish)]
    [TestCase(SkillTargetType.Salvage, CharacterControlType.MonsterDeadShip)]
    [TestCase(SkillTargetType.Repair, CharacterControlType.MonsterRepairable)]
    public void A_life_skill_on_its_resource_or_building_passes(SkillTargetType targetType,
        CharacterControlType controlType)
    {
        Assert.That(CastCheck.CheckTarget(Skill(targetType), Caster(), Character(controlType)), Is.Null);
        Assert.That(CastCheck.CheckTarget(Skill(targetType, isHelpful: true), Caster(), Character(controlType)),
            Is.Null);
    }

    [TestCase(SkillTargetType.Tree, CharacterControlType.MonsterMine, "skill-check.tree-only")]
    [TestCase(SkillTargetType.Mine, CharacterControlType.MonsterTree, "skill-check.mine-only")]
    [TestCase(SkillTargetType.Fish, CharacterControlType.MonsterDeadShip, "skill-check.fish-only")]
    [TestCase(SkillTargetType.Salvage, CharacterControlType.MonsterFish, "skill-check.salvage-only")]
    [TestCase(SkillTargetType.Repair, CharacterControlType.MonsterTree, "skill-check.cannot-repair")]
    [TestCase(SkillTargetType.Tree, CharacterControlType.Monster, "skill-check.tree-only")]
    [TestCase(SkillTargetType.Repair, CharacterControlType.Player, "skill-check.cannot-repair")]
    public void A_life_skill_on_a_wrong_target_fails_with_its_message(SkillTargetType targetType,
        CharacterControlType controlType, string key)
    {
        AssertRefusal(CastCheck.CheckTarget(Skill(targetType), Caster(), Character(controlType)), key);
    }

    [Test]
    public void A_life_skill_on_a_dead_resource_fails_with_the_dead_target_message()
    {
        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.Tree), Caster(),
            Character(CharacterControlType.MonsterTree, isDead: true)), "skill-check.dead-target");
    }

    [TestCase(CharacterControlType.MonsterTree)]
    [TestCase(CharacterControlType.MonsterMine)]
    [TestCase(CharacterControlType.MonsterFish)]
    [TestCase(CharacterControlType.MonsterDeadShip)]
    public void A_fight_skill_on_a_resource_fails_with_the_wrong_target_message(CharacterControlType controlType)
    {
        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.Enemy), Caster(), Character(controlType)),
            "skill-check.wrong-target");
    }

    [Test]
    public void A_harmful_skill_on_the_main_character_fails_before_the_party_check()
    {
        var caster = Caster() with { TeamLeaderId = TeamLeaderId };

        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, caster), "skill-check.harmful-on-self");
    }

    [Test]
    public void A_harmful_skill_on_a_party_member_fails()
    {
        var caster = Caster() with { TeamLeaderId = TeamLeaderId };
        var member = Character(CharacterControlType.Player) with { TeamLeaderId = TeamLeaderId };

        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, member),
            "skill-check.harmful-on-party");
    }

    [TestCase(SkillTargetType.PlayerDead, true, CharacterControlType.Player, true, 0u)]
    [TestCase(SkillTargetType.Team, true, CharacterControlType.Player, false, TeamLeaderId)]
    [TestCase(SkillTargetType.Enemy, false, CharacterControlType.Monster, false, 0u)]
    [TestCase(SkillTargetType.All, true, CharacterControlType.Player, false, 0u)]
    public void A_right_target_passes_the_target_checks(SkillTargetType targetType, bool isHelpful,
        CharacterControlType controlType, bool isDead, uint teamLeaderId)
    {
        var caster = Caster() with { TeamLeaderId = TeamLeaderId };
        var target = Character(controlType, isDead) with { TeamLeaderId = teamLeaderId };

        Assert.That(CastCheck.CheckTarget(Skill(targetType, isHelpful), caster, target), Is.Null);
    }

    [Test]
    public void A_harmful_skill_on_a_character_of_the_same_side_fails_as_on_a_party_member()
    {
        var caster = Caster() with { Side = SideId, PlayerKilling = PlayerKillingFlags.Map, GuildId = GuildId };
        var target = Character(CharacterControlType.Player) with { Side = SideId, GuildId = GuildId };

        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, target),
            "skill-check.harmful-on-party");
    }

    [Test]
    public void A_harmful_skill_on_a_party_member_fails_before_the_side_check()
    {
        var caster = Caster() with { TeamLeaderId = TeamLeaderId, Side = SideId };
        var member = Character(CharacterControlType.Player) with { TeamLeaderId = TeamLeaderId, Side = SideId + 1 };

        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, member),
            "skill-check.harmful-on-party");
    }


    [TestCase(PlayerKillingFlags.Own)]
    [TestCase(PlayerKillingFlags.Map)]
    public void A_harmful_skill_on_a_guild_mate_fails_while_the_attacker_has_a_flag_and_no_guild_flag(
        PlayerKillingFlags flags)
    {
        var caster = Caster() with { PlayerKilling = flags, GuildId = GuildId };
        var target = Character(CharacterControlType.Player) with { GuildId = GuildId };

        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, target),
            "skill-check.harmful-on-guild");
    }

    [Test]
    public void A_harmful_skill_on_a_guild_mate_passes_while_the_attacker_has_the_guild_flag()
    {
        var caster = Caster() with
        {
            PlayerKilling = PlayerKillingFlags.Map | PlayerKillingFlags.Guild, GuildId = GuildId
        };
        var target = Character(CharacterControlType.Player) with { GuildId = GuildId };

        Assert.That(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, target), Is.Null);
    }

    [Test]
    public void Side_0_and_guild_id_0_are_no_side_and_no_guild()
    {
        var caster = Caster() with { PlayerKilling = PlayerKillingFlags.Map };
        var target = Character(CharacterControlType.Player);

        Assert.That(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, target), Is.Null);
    }

    [TestCase(false, TestName = "{m}(player)")]
    [TestCase(true, TestName = "{m}(ship of a player)")]
    public void A_harmful_skill_on_a_player_fails_while_the_attacker_has_no_player_killing_flag(bool isShip)
    {
        var target = Character(CharacterControlType.Player) with
        {
            ShipLook = isShip ? new ShipLook(1, 0, 0) : null,
        };

        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.All), Caster(), target),
            "skill-check.harmful-on-player");
    }

    [Test]
    public void The_default_skill_on_a_player_fails_while_the_attacker_has_no_player_killing_flag()
    {
        AssertRefusal(CastCheck.CheckTarget(DefaultSkill(), Caster(), Character(CharacterControlType.Player)),
            "skill-check.harmful-on-player", hasName: false);
    }

    [TestCase(PlayerKillingFlags.Own)]
    [TestCase(PlayerKillingFlags.Map)]
    [TestCase(PlayerKillingFlags.Guild)]
    public void A_harmful_skill_on_a_player_passes_while_the_attacker_has_a_player_killing_flag(PlayerKillingFlags flags)
    {
        var caster = Caster() with { PlayerKilling = flags };

        Assert.That(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, Character(CharacterControlType.Player)),
            Is.Null);
    }

    [Test]
    public void The_player_checks_read_the_flags_of_the_attacker_and_not_of_the_target()
    {
        var flagged = Character(CharacterControlType.Player) with
        {
            PlayerKilling = PlayerKillingFlags.Own | PlayerKillingFlags.Map | PlayerKillingFlags.Guild,
        };
        var unflagged = Character(CharacterControlType.Player);
        var caster = Caster() with { PlayerKilling = PlayerKillingFlags.Map };

        AssertRefusal(CastCheck.CheckTarget(Skill(SkillTargetType.All), Caster(), flagged),
            "skill-check.harmful-on-player");
        Assert.That(CastCheck.CheckTarget(Skill(SkillTargetType.All), caster, unflagged), Is.Null);
    }

    [Test]
    public void A_self_skill_and_a_team_skill_pass_on_the_caster()
    {
        Assert.That(CastCheck.CheckTarget(Skill(SkillTargetType.Self), Caster(), Caster()), Is.Null);
        Assert.That(CastCheck.CheckTarget(Skill(SkillTargetType.Team, isHelpful: true), Caster(), Caster()), Is.Null);
    }

    private static void AssertRefusal(CastRefusal? refusal, string key, bool hasName = true)
    {
        Assert.That(refusal?.Text?.Key, Is.EqualTo(key));

        if (hasName)
        {
            Assert.That(refusal!.Text!.Arguments?["name"], Is.EqualTo(SkillName));
        }
    }

    private void Learn(bool isActive, int manaCost, int energyCost)
    {
        _skillBag.Change(new SkillBagChangedEvent(CasterId, SkillBagSyncType.Initial, DefaultSkillId,
        [
            new BagSkill(SkillId, isActive, 1, manaCost, 0, energyCost, 0f, CastArea.None),
            new BagSkill(DefaultSkillId, true, 1, 0, 0, 0, 0f, CastArea.None),
        ]));
    }

    private void ChangeStates(params int[] ids)
    {
        _states.Change(Array.ConvertAll(ids, id => new CharacterSkillState(id, 1)), SkillStateListType.Full,
            DateTime.UtcNow);
    }

    private static SkillEntry DefaultSkill()
    {
        return new SkillEntry
        {
            Id = DefaultSkillId, Name = "Bare Hand",
            Target = new SkillTarget { Type = SkillTargetType.Enemy, Distance = 1f }, RequiredEquipment = [],
        };
    }

    private static SkillEntry Skill(SkillTargetType targetType, bool isHelpful = false,
        EquipmentSlot? conchSlot = null)
    {
        return new SkillEntry
        {
            Id = SkillId, Name = SkillName, IsHelpful = isHelpful,
            Target = new SkillTarget { Type = targetType, Distance = 8f },
            RequiredEquipment = conchSlot is { } slot
                ? [[new EquipmentMatch { Slot = (int)slot, TypeId = 29 }]]
                : [[new EquipmentMatch { Slot = (int)EquipmentSlot.RightHand, TypeId = 1 }]],
        };
    }

    private static SkillEntry ItemSkill(float? cooldown)
    {
        return new SkillEntry
        {
            Id = ItemSkillId, Name = "Grenade",
            Target = new SkillTarget { Type = SkillTargetType.Enemy, Distance = 10f },
            RequiredEquipment = [],
            Cast = new SkillCast { Cooldown = cooldown is { } number ? new LevelValue { Number = number } : null },
        };
    }

    private static BagItem Conch(int energy)
    {
        return new BagItem(1, 0, 1, 100, 100, energy, 100, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static CharacterState Caster()
    {
        return Character(CharacterControlType.Player) with { WorldId = CasterId, Mana = CasterMana };
    }

    private static CharacterState Character(CharacterControlType controlType, bool isDead = false)
    {
        return new CharacterState(OtherId, controlType, 1, $"Character {OtherId}", Vector2.Zero, 0,
            isDead ? CharacterLifeState.Dying : CharacterLifeState.Idle, 0, 0, string.Empty, string.Empty, 0, 1, 100,
            100, 20, 20, 0, 0, 0, 5, 0, 0f, null, null, OtherId, $"Character {OtherId}");
    }
}
