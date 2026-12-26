using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Quests;

public class QuestProgressAnnouncerTests
{
    private const int ShriveledLeaf = 4405;

    private const int ForestSpirit = 103;

    private const uint TargetId = 1500;

    private QuestProgressAnnouncer _announcer;

    [SetUp]
    public void CreateAnnouncer()
    {
        _announcer = new QuestProgressAnnouncer(
            new ItemTable([new ItemEntry { Id = ShriveledLeaf, Name = "Shriveled Leaf" }]),
            new CharacterTable([new CharacterEntry { Id = ForestSpirit, Name = "Forest Spirit" }]));
    }

    [Test]
    public void An_item_progress_shows_at_once_with_the_name_from_the_item_table()
    {
        var text = _announcer.Receive(Progress(QuestObjectiveKind.Item, ShriveledLeaf, 10, 3), null);

        AssertText(text, "quest.progress.item", "Shriveled Leaf", 3, 10);
    }

    [Test]
    public void A_kill_progress_with_no_attack_target_shows_at_once_with_the_name_from_the_character_table()
    {
        var text = _announcer.Receive(Progress(QuestObjectiveKind.Kill, ForestSpirit, 5, 1), null);

        AssertText(text, "quest.progress.kill", "Forest Spirit", 1, 5);
    }

    [Test]
    public void A_kill_progress_waits_until_the_live_attack_target_dies()
    {
        var waiting = _announcer.Receive(Progress(QuestObjectiveKind.Kill, ForestSpirit, 5, 2), Target(TargetId));

        var released = _announcer.Release(TargetId);

        Assert.That(waiting, Is.Null);
        Assert.That(released, Has.Count.EqualTo(1));
        AssertText(released[0], "quest.progress.kill", "Forest Spirit", 2, 5);
        Assert.That(_announcer.Release(TargetId), Is.Empty);
    }

    [Test]
    public void A_kill_progress_shows_at_once_when_the_attack_target_is_already_dead()
    {
        var text = _announcer.Receive(Progress(QuestObjectiveKind.Kill, ForestSpirit, 5, 2),
            Target(TargetId, CharacterLifeState.Dying));

        AssertText(text, "quest.progress.kill", "Forest Spirit", 2, 5);
        Assert.That(_announcer.Release(TargetId), Is.Empty);
    }

    [Test]
    public void An_item_progress_does_not_wait_for_the_attack_target()
    {
        var text = _announcer.Receive(Progress(QuestObjectiveKind.Item, ShriveledLeaf, 10, 4), Target(TargetId));

        AssertText(text, "quest.progress.item", "Shriveled Leaf", 4, 10);
        Assert.That(_announcer.Release(TargetId), Is.Empty);
    }

    [Test]
    public void The_death_of_another_character_keeps_the_kill_progress_waiting()
    {
        _announcer.Receive(Progress(QuestObjectiveKind.Kill, ForestSpirit, 5, 2), Target(TargetId));

        Assert.That(_announcer.Release(TargetId + 1), Is.Empty);
        Assert.That(_announcer.Release(TargetId), Has.Count.EqualTo(1));
    }

    [Test]
    public void A_clear_drops_the_waiting_kill_progress()
    {
        _announcer.Receive(Progress(QuestObjectiveKind.Kill, ForestSpirit, 5, 2), Target(TargetId));

        _announcer.Clear();

        Assert.That(_announcer.Release(TargetId), Is.Empty);
    }

    [TestCase(QuestObjectiveKind.Kill, "quest.progress.unknown-kill")]
    [TestCase(QuestObjectiveKind.Item, "quest.progress.unknown-item")]
    public void A_progress_of_an_id_that_is_not_in_the_table_shows_the_unknown_text(QuestObjectiveKind kind,
        string key)
    {
        var text = _announcer.Receive(Progress(kind, 9999, 3, 1), null);

        Assert.That(text!.Key, Is.EqualTo(key));
        Assert.That(text.Arguments, Does.Not.ContainKey("name"));
        Assert.That(text.Arguments, Contains.Key("current").WithValue(1));
        Assert.That(text.Arguments, Contains.Key("count").WithValue(3));
    }

    private static CharacterState Target(uint worldId, CharacterLifeState lifeState = CharacterLifeState.Fighting)
    {
        return new CharacterState(worldId, CharacterControlType.Monster, ForestSpirit, "Forest Spirit", Vector2.Zero, 0,
            lifeState, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 0, 0, 0, 0, 0, 0, 0, 0f, null, null, 0,
            string.Empty);
    }

    private static QuestProgressChangedEvent Progress(QuestObjectiveKind kind, int targetId, int count,
        int currentCount)
    {
        return new QuestProgressChangedEvent(kind, targetId, count, currentCount);
    }

    private static void AssertText(LocalizedText? text, string key, string name, int currentCount, int count)
    {
        Assert.That(text, Is.Not.Null);
        Assert.That(text!.Key, Is.EqualTo(key));
        Assert.That(text.Arguments, Contains.Key("name").WithValue(name));
        Assert.That(text.Arguments, Contains.Key("current").WithValue(currentCount));
        Assert.That(text.Arguments, Contains.Key("count").WithValue(count));
    }
}
