using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.Skills;

public class ArmedSkillTests
{
    private const uint CasterId = 1;

    private const uint TeamLeaderId = 1;

    private const uint OtherId = 2;

    [TestCase(SkillTargetType.Self, 0f, true)]
    [TestCase(SkillTargetType.Self, 0.5f, true)]
    [TestCase(SkillTargetType.Enemy, 0f, true)]
    [TestCase(SkillTargetType.All, 0f, true)]
    [TestCase(SkillTargetType.Enemy, 8f, false)]
    [TestCase(SkillTargetType.Team, 6f, false)]
    public void A_skill_on_the_caster_or_with_no_distance_casts_at_once(SkillTargetType targetType, float distance,
        bool isAtOnce)
    {
        Assert.That(ArmedSkill.IsAtOnce(Skill(targetType, distance)), Is.EqualTo(isAtOnce));
    }

    [TestCase(SkillTargetType.Enemy, 8f, null, CastKind.Character)]
    [TestCase(SkillTargetType.Enemy, 4f, SkillAreaKind.Splash, CastKind.Character)]
    [TestCase(SkillTargetType.Enemy, 6f, SkillAreaKind.Area, CastKind.Ground)]
    [TestCase(SkillTargetType.Self, 0f, null, CastKind.Self)]
    [TestCase(SkillTargetType.Self, 0.5f, null, CastKind.Self)]
    [TestCase(SkillTargetType.All, 0f, null, CastKind.Self)]
    [TestCase(SkillTargetType.Enemy, 0f, SkillAreaKind.Area, CastKind.CasterPosition)]
    [TestCase(SkillTargetType.Self, 0f, SkillAreaKind.Area, CastKind.CasterPosition)]
    public void The_cast_kind_comes_from_the_target_type_the_distance_and_the_area_kind(SkillTargetType targetType,
        float distance, SkillAreaKind? areaKind, CastKind castKind)
    {
        var skill = Skill(targetType, distance);
        skill.Target.Area = areaKind is { } kind ? new SkillArea { Kind = kind } : null;

        Assert.That(ArmedSkill.FindCastKind(skill), Is.EqualTo(castKind));
    }

    [Test]
    public void A_second_arm_replaces_the_armed_skill_and_each_change_is_told()
    {
        var armedSkill = new ArmedSkill();
        var first = Skill(SkillTargetType.Enemy, 8f);
        var second = Skill(SkillTargetType.Enemy, 6f);
        var changes = 0;

        armedSkill.Changed += () => changes++;

        armedSkill.Arm(first);
        armedSkill.Arm(second);

        Assert.That(armedSkill.Skill, Is.SameAs(second));
        Assert.That(changes, Is.EqualTo(2));
    }

    [Test]
    public void A_cancel_disarms_the_skill_and_a_cancel_with_no_armed_skill_tells_nothing()
    {
        var armedSkill = new ArmedSkill();
        var changes = 0;

        armedSkill.Arm(Skill(SkillTargetType.Enemy, 8f));
        armedSkill.Changed += () => changes++;

        armedSkill.Cancel();
        armedSkill.Cancel();

        Assert.That(armedSkill.Skill, Is.Null);
        Assert.That(changes, Is.EqualTo(1));
    }

    [Test]
    public void No_character_is_a_target_while_no_skill_is_armed()
    {
        Assert.That(new ArmedSkill().CanCastOn(Caster(), Character(CharacterControlType.Monster)), Is.False);
    }

    [TestCase(CharacterControlType.Monster, false, true)]
    [TestCase(CharacterControlType.Monster, true, false)]
    [TestCase(CharacterControlType.Player, false, false)]
    [TestCase(CharacterControlType.Npc, false, false)]
    [TestCase(CharacterControlType.MonsterTree, false, false)]
    public void A_skill_on_an_enemy_takes_a_live_monster(CharacterControlType controlType, bool isDead,
        bool canCast)
    {
        Assert.That(Armed(SkillTargetType.Enemy).CanCastOn(Caster(), Character(controlType, isDead)),
            Is.EqualTo(canCast));
    }

    [Test]
    public void A_skill_on_an_enemy_does_not_take_the_caster()
    {
        Assert.That(Armed(SkillTargetType.Enemy).CanCastOn(Caster(), Caster()), Is.False);
    }

    [TestCase(false, TestName = "{m}(player)")]
    [TestCase(true, TestName = "{m}(ship of a player)")]
    public void A_skill_on_an_enemy_takes_a_pk_enemy(bool isShip)
    {
        var caster = Caster() with { PlayerKilling = PlayerKillingFlags.Map };
        var target = Character(CharacterControlType.Player) with { ShipLook = isShip ? new ShipLook(1, 0, 0) : null };

        Assert.That(Armed(SkillTargetType.Enemy).CanCastOn(caster, target), Is.True);
    }

    [Test]
    public void A_skill_on_an_enemy_does_not_take_a_player_that_is_not_a_pk_enemy()
    {
        var caster = Caster() with { PlayerKilling = PlayerKillingFlags.Map, TeamLeaderId = TeamLeaderId };
        var member = Character(CharacterControlType.Player) with { TeamLeaderId = TeamLeaderId };
        var dead = Character(CharacterControlType.Player, isDead: true);

        Assert.That(Armed(SkillTargetType.Enemy).CanCastOn(Caster(), Character(CharacterControlType.Player)),
            Is.False);
        Assert.That(Armed(SkillTargetType.Enemy).CanCastOn(caster, member), Is.False);
        Assert.That(Armed(SkillTargetType.Enemy).CanCastOn(caster, dead), Is.False);
    }

    [TestCase(TeamLeaderId, false, true)]
    [TestCase(TeamLeaderId, true, false)]
    [TestCase(0u, false, false)]
    [TestCase(7u, false, false)]
    public void A_skill_on_the_team_takes_a_live_player_of_the_same_team(uint teamLeaderId, bool isDead, bool canCast)
    {
        var caster = Caster() with { TeamLeaderId = TeamLeaderId };
        var member = Character(CharacterControlType.Player, isDead) with { TeamLeaderId = teamLeaderId };

        Assert.That(Armed(SkillTargetType.Team).CanCastOn(caster, member), Is.EqualTo(canCast));
    }

    [Test]
    public void A_skill_on_the_team_takes_the_caster_with_no_team()
    {
        Assert.That(Armed(SkillTargetType.Team).CanCastOn(Caster(), Caster()), Is.True);
    }

    [Test]
    public void A_skill_on_the_team_does_not_take_a_monster_with_the_team_leader_id_of_the_caster()
    {
        var caster = Caster() with { TeamLeaderId = TeamLeaderId };
        var monster = Character(CharacterControlType.Monster) with { TeamLeaderId = TeamLeaderId };

        Assert.That(Armed(SkillTargetType.Team).CanCastOn(caster, monster), Is.False);
    }

    [TestCase(CharacterControlType.Player, true, true)]
    [TestCase(CharacterControlType.Player, false, false)]
    [TestCase(CharacterControlType.Monster, true, false)]
    public void A_skill_on_a_dead_player_takes_only_a_dead_player(CharacterControlType controlType, bool isDead,
        bool canCast)
    {
        Assert.That(Armed(SkillTargetType.PlayerDead).CanCastOn(Caster(), Character(controlType, isDead)),
            Is.EqualTo(canCast));
    }

    [TestCase(SkillTargetType.All, CharacterControlType.Player, false, true)]
    [TestCase(SkillTargetType.All, CharacterControlType.Monster, false, true)]
    [TestCase(SkillTargetType.Scene, CharacterControlType.Player, false, true)]
    [TestCase(SkillTargetType.All, CharacterControlType.Player, true, false)]
    [TestCase(SkillTargetType.All, CharacterControlType.Npc, false, false)]
    [TestCase(SkillTargetType.All, CharacterControlType.NpcEvent, false, false)]
    public void A_skill_on_all_takes_a_live_character_that_is_not_an_npc(SkillTargetType targetType,
        CharacterControlType controlType, bool isDead, bool canCast)
    {
        Assert.That(Armed(targetType).CanCastOn(Caster(), Character(controlType, isDead)), Is.EqualTo(canCast));
    }

    [Test]
    public void A_skill_on_all_except_the_caster_does_not_take_the_caster()
    {
        Assert.That(Armed(SkillTargetType.ExceptSelf).CanCastOn(Caster(), Caster()), Is.False);
        Assert.That(Armed(SkillTargetType.ExceptSelf).CanCastOn(Caster(), Character(CharacterControlType.Player)),
            Is.True);
    }

    [TestCase(SkillTargetType.Tree, CharacterControlType.MonsterTree)]
    [TestCase(SkillTargetType.Mine, CharacterControlType.MonsterMine)]
    [TestCase(SkillTargetType.Fish, CharacterControlType.MonsterFish)]
    [TestCase(SkillTargetType.Salvage, CharacterControlType.MonsterDeadShip)]
    [TestCase(SkillTargetType.Repair, CharacterControlType.MonsterRepairable)]
    public void A_life_skill_takes_a_live_target_of_its_control_type(SkillTargetType targetType,
        CharacterControlType controlType)
    {
        Assert.That(Armed(targetType).CanCastOn(Caster(), Character(controlType)), Is.True);
        Assert.That(Armed(targetType).CanCastOn(Caster(), Character(controlType, isDead: true)), Is.False);
    }

    [TestCase(SkillTargetType.Tree, CharacterControlType.MonsterMine)]
    [TestCase(SkillTargetType.Mine, CharacterControlType.MonsterTree)]
    [TestCase(SkillTargetType.Fish, CharacterControlType.MonsterDeadShip)]
    [TestCase(SkillTargetType.Salvage, CharacterControlType.MonsterFish)]
    [TestCase(SkillTargetType.Repair, CharacterControlType.Monster)]
    [TestCase(SkillTargetType.Tree, CharacterControlType.Player)]
    public void A_life_skill_does_not_take_a_target_of_another_control_type(SkillTargetType targetType,
        CharacterControlType controlType)
    {
        Assert.That(Armed(targetType).CanCastOn(Caster(), Character(controlType)), Is.False);
    }

    [Test]
    public void An_area_skill_on_the_ground_takes_no_character()
    {
        var armedSkill = new ArmedSkill();
        var skill = Skill(SkillTargetType.Enemy, 6f);
        skill.Target.Area = new SkillArea { Kind = SkillAreaKind.Area };

        armedSkill.Arm(skill);

        Assert.That(armedSkill.CanCastOn(Caster(), Character(CharacterControlType.Monster)), Is.False);
    }

    private static ArmedSkill Armed(SkillTargetType targetType)
    {
        var armedSkill = new ArmedSkill();

        armedSkill.Arm(Skill(targetType, 8f));

        return armedSkill;
    }

    private static SkillEntry Skill(SkillTargetType targetType, float distance)
    {
        return new SkillEntry
        {
            Id = 222, Name = "Break Armor", Target = new SkillTarget { Type = targetType, Distance = distance },
        };
    }

    private static CharacterState Caster()
    {
        return Character(CharacterControlType.Player) with { WorldId = CasterId };
    }

    private static CharacterState Character(CharacterControlType controlType, bool isDead = false)
    {
        return new CharacterState(OtherId, controlType, 1, $"Character {OtherId}", Vector2.Zero, 0,
            isDead ? CharacterLifeState.Dying : CharacterLifeState.Idle, 0, 0, string.Empty, string.Empty, 0, 1, 100,
            100, 20, 20, 0, 0, 0, 5, 0, 0f, null, null, OtherId, $"Character {OtherId}");
    }
}
