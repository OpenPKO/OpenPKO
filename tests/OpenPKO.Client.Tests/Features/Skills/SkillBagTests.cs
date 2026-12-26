using NUnit.Framework;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.Skills;

public class SkillBagTests
{
    private const uint PlayerId = 4;

    private const int Swordsman = 1;

    private const int Hunter = 2;

    [Test]
    public void A_full_sync_replaces_all_skills()
    {
        var bag = new SkillBag();
        bag.Change(Sync(SkillBagSyncType.Initial, Skill(25, 1), Skill(28, 2)));

        bag.Change(Sync(SkillBagSyncType.Initial, Skill(65, 3)));

        Assert.That(bag.Skills, Is.EqualTo(new[] { Skill(65, 3) }));
    }

    [Test]
    public void An_add_puts_the_new_skill_after_the_skills_in_the_bag()
    {
        var bag = new SkillBag();
        bag.Change(Sync(SkillBagSyncType.Initial, Skill(25, 1)));

        bag.Change(Sync(SkillBagSyncType.Add, Skill(65, 1)));

        Assert.That(bag.Skills, Is.EqualTo(new[] { Skill(25, 1), Skill(65, 1) }));
    }

    [Test]
    public void A_modify_changes_the_given_skill_in_its_place_and_keeps_the_others()
    {
        var bag = new SkillBag();
        bag.Change(Sync(SkillBagSyncType.Initial, Skill(25, 1), Skill(28, 2), Skill(65, 1)));

        bag.Change(Sync(SkillBagSyncType.Modify, Skill(28, 3)));

        Assert.That(bag.Skills, Is.EqualTo(new[] { Skill(25, 1), Skill(28, 3), Skill(65, 1) }));
        Assert.That(bag.Find(28), Is.EqualTo(Skill(28, 3)));
    }

    [TestCase(SkillBagSyncType.Add)]
    [TestCase(SkillBagSyncType.Modify)]
    public void Level_zero_removes_the_skill(SkillBagSyncType syncType)
    {
        var bag = new SkillBag();
        bag.Change(Sync(SkillBagSyncType.Initial, Skill(25, 1), Skill(28, 2)));

        bag.Change(Sync(syncType, Skill(28, 0)));

        Assert.That(bag.Skills, Is.EqualTo(new[] { Skill(25, 1) }));
        Assert.That(bag.Find(28), Is.Null);
    }

    [Test]
    public void Level_zero_of_a_skill_that_is_not_in_the_bag_adds_nothing()
    {
        var bag = new SkillBag();

        bag.Change(Sync(SkillBagSyncType.Modify, Skill(28, 0)));

        Assert.That(bag.Skills, Is.Empty);
    }

    [Test]
    public void A_sync_of_an_unknown_type_changes_nothing()
    {
        var bag = new SkillBag();
        bag.Change(Sync(SkillBagSyncType.Initial, Skill(25, 1)));

        bag.Change(Sync((SkillBagSyncType)3, Skill(25, 0), Skill(65, 1)));

        Assert.That(bag.Skills, Is.EqualTo(new[] { Skill(25, 1) }));
    }

    [Test]
    public void A_clear_empties_the_bag()
    {
        var bag = new SkillBag();
        bag.Change(Sync(SkillBagSyncType.Initial, Skill(25, 1)));

        bag.Clear();

        Assert.That(bag.Skills, Is.Empty);
    }

    [Test]
    public void Each_change_and_the_clear_raise_the_change_event()
    {
        var bag = new SkillBag();
        var changes = 0;
        bag.Changed += () => changes++;

        bag.Change(Sync(SkillBagSyncType.Initial, Skill(25, 1)));
        bag.Change(Sync(SkillBagSyncType.Modify, Skill(25, 2)));
        bag.Clear();

        Assert.That(changes, Is.EqualTo(3));
    }

    [Test]
    public void A_skill_that_the_player_cannot_upgrade_has_no_top_level()
    {
        var skill = new SkillEntry { IsPlayerUpgradable = false, MaxLevel = 10 };

        Assert.That(SkillBag.FindTopLevel(skill, Swordsman), Is.Null);
    }

    [Test]
    public void A_skill_for_other_jobs_has_no_top_level()
    {
        var skill = new SkillEntry { IsPlayerUpgradable = true, RequiredJobIds = [Hunter], MaxLevel = 10 };

        Assert.That(SkillBag.FindTopLevel(skill, Swordsman), Is.Null);
    }

    [Test]
    public void A_skill_for_the_job_of_the_character_has_the_max_level_as_top_level()
    {
        var skill = new SkillEntry { IsPlayerUpgradable = true, RequiredJobIds = [Hunter, Swordsman], MaxLevel = 10 };

        Assert.That(SkillBag.FindTopLevel(skill, Swordsman), Is.EqualTo(10));
    }

    [Test]
    public void A_skill_for_any_job_has_the_max_level_as_top_level()
    {
        var skill = new SkillEntry { IsPlayerUpgradable = true, RequiredJobIds = [], MaxLevel = 2 };

        Assert.That(SkillBag.FindTopLevel(skill, Swordsman), Is.EqualTo(2));
    }

    private static SkillBagChangedEvent Sync(SkillBagSyncType syncType, params BagSkill[] skills)
    {
        return new SkillBagChangedEvent(PlayerId, syncType, 25, skills);
    }

    private static BagSkill Skill(int id, int level)
    {
        return new BagSkill(id, true, level, 10, 0, 0, 2f, CastArea.None);
    }
}
