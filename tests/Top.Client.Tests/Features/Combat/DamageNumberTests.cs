using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Top.Client.Features.Combat;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;

namespace Top.Client.Tests.Features.Combat;

public class DamageNumberTests
{
    private const uint MainCharacterId = 1;

    private const uint OtherPlayerId = 2;

    private const uint MonsterId = 11;

    private const uint OtherMonsterId = 12;

    private const int StartHealth = 100;

    private static CharacterState Character(uint worldId)
    {
        var controlType = worldId >= MonsterId ? CharacterControlType.Monster : CharacterControlType.Player;

        return new CharacterState(worldId, controlType, 1, $"Character {worldId}", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, StartHealth, StartHealth, 20, 20, 0, 0, 0, 5, 0, 0f, null, null,
            worldId, $"Character {worldId}");
    }

    private static CharacterHitEvent Hit(uint targetId, uint attackerId, int? health, bool isMissed = false,
        bool isDead = false, HitResult? source = null)
    {
        return new CharacterHitEvent(targetId, attackerId, 25,
            new HitResult(isDead, new ChangedAttributes { Health = health }), source, isCritical: false, isMissed,
            knockBackPosition: null);
    }

    private static DamageNumber[] List(CharacterHitEvent hit, bool isSourceInView = true)
    {
        return DamageNumber.ListForHit(hit, Character(hit.WorldId), isSourceInView ? Character(hit.SourceId) : null,
            MainCharacterId).ToArray();
    }

    [TestCase(MonsterId, MainCharacterId, 70, "subblood")]
    [TestCase(MonsterId, OtherPlayerId, 70, "subblood")]
    [TestCase(MonsterId, OtherMonsterId, 70, "subblood")]
    [TestCase(OtherPlayerId, MainCharacterId, 70, "subblood")]
    [TestCase(MainCharacterId, MonsterId, 70, "subblood2")]
    [TestCase(MainCharacterId, OtherPlayerId, 70, "subblood2")]
    [TestCase(OtherPlayerId, MonsterId, 70, "subblood2")]
    [TestCase(MonsterId, MainCharacterId, 100, "addblood")]
    [TestCase(OtherPlayerId, MainCharacterId, 130, "addblood")]
    [TestCase(MainCharacterId, OtherPlayerId, 130, "addblood2")]
    [TestCase(OtherPlayerId, MonsterId, 130, "addblood2")]
    public void A_health_change_shows_its_amount_in_the_texture_of_the_target_and_attacker_pair(uint targetId,
        uint attackerId, int health, string texture)
    {
        var number = List(Hit(targetId, attackerId, health)).Single();

        Assert.That(number, Is.EqualTo(new DamageNumber(targetId, texture, Math.Abs(health - StartHealth), 0)));
    }

    [TestCase(MonsterId, MainCharacterId, "submiss")]
    [TestCase(MonsterId, OtherPlayerId, "submiss")]
    [TestCase(OtherPlayerId, MainCharacterId, "submiss")]
    [TestCase(MainCharacterId, MonsterId, "submiss2")]
    [TestCase(OtherPlayerId, MonsterId, "submiss2")]
    public void A_miss_shows_the_miss_texture_of_the_target_and_attacker_pair(uint targetId, uint attackerId,
        string texture)
    {
        var number = List(Hit(targetId, attackerId, health: null, isMissed: true)).Single();

        Assert.That(number, Is.EqualTo(new DamageNumber(targetId, texture, Amount: null, 0)));
    }

    [Test]
    public void A_hit_by_an_attacker_out_of_view_on_a_player_shows_the_second_texture()
    {
        var number = List(Hit(MainCharacterId, MonsterId, 60), isSourceInView: false).Single();

        Assert.That(number.Texture, Is.EqualTo("subblood2"));
    }

    [Test]
    public void The_attacker_health_change_shows_on_the_attacker_with_the_target_as_its_attacker_and_no_delay()
    {
        var numbers = List(Hit(MonsterId, MainCharacterId, 60,
            source: new HitResult(IsDead: false, new ChangedAttributes { Health = 90 })));

        Assert.That(numbers, Is.EqualTo(new[]
        {
            new DamageNumber(MonsterId, "subblood", 40, 0),
            new DamageNumber(MainCharacterId, "subblood2", 10, 0),
        }));
    }

    [Test]
    public void The_numbers_of_one_hit_on_one_character_start_100_milliseconds_apart()
    {
        var numbers = List(Hit(MonsterId, OtherPlayerId, 60, isMissed: true,
            source: new HitResult(IsDead: false, new ChangedAttributes { Health = 90 })));

        Assert.That(numbers.Select(number => number.Delay), Is.EqualTo(new[]
        {
            TimeSpan.Zero, TimeSpan.FromMilliseconds(100), TimeSpan.Zero,
        }));
    }

    [Test]
    public void The_hit_that_kills_the_main_character_shows_no_number()
    {
        Assert.That(List(Hit(MainCharacterId, MonsterId, 0, isDead: true)), Is.Empty);
    }

    [Test]
    public void The_hit_that_kills_another_character_shows_its_number()
    {
        Assert.That(List(Hit(MonsterId, MainCharacterId, 0, isDead: true)).Single().Amount, Is.EqualTo(StartHealth));
    }

    [Test]
    public void A_target_out_of_view_and_a_hit_with_no_health_show_no_number()
    {
        var hit = Hit(MonsterId, MainCharacterId, 60);

        Assert.That(DamageNumber.ListForHit(hit, target: null, Character(MainCharacterId), MainCharacterId),
            Is.Empty);
        Assert.That(List(Hit(MonsterId, MainCharacterId, health: null)), Is.Empty);
    }

    [TestCase(OtherPlayerId, 70, "subblood2")]
    [TestCase(MonsterId, 70, "subblood")]
    [TestCase(OtherPlayerId, 130, "addblood2")]
    public void A_skill_state_health_change_shows_as_a_hit_with_no_attacker(uint worldId, int health,
        string texture)
    {
        Assert.That(DamageNumber.ListForChange(Character(worldId), health),
            Is.EqualTo(new[] { new DamageNumber(worldId, texture, 30, 0) }));
    }
}
