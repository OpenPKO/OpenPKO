using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Cli.Tests.Features.Play.Steps;

public class SpendStatPointStepTests : ScenarioTest
{
    [TestCase("str", CharacterStat.Strength)]
    [TestCase("agi", CharacterStat.Agility)]
    [TestCase("con", CharacterStat.Constitution)]
    [TestCase("spr", CharacterStat.Spirit)]
    [TestCase("acc", CharacterStat.Accuracy)]
    public void Spend_stat_point_sends_one_point_to_the_stat_and_ends_at_the_reassign_sync(string name,
        CharacterStat stat)
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<SpendStatPointCommand>(command =>
            [Reassign(PlayerId, command.Stat, 49, 4)]);

        var exitCode = Run("play Observer", $"spend-stat-point {name}");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<SpendStatPointCommand>().Single().Stat, Is.EqualTo(stat));
        Assert.That(Output.ToString(),
            Does.Contain($"line 2: spend-stat-point {name}: done, base {name} is 49, 4 stat points left"));
    }

    [Test]
    public void Spend_stat_point_does_not_end_at_another_sync_type_or_at_a_sync_of_another_character()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<SpendStatPointCommand>(_ =>
        [
            new CharacterAttributesChangedEvent(PlayerId, AttributeChangeReason.Equipment,
                new ChangedAttributes { StatPoints = 4 }),
            Reassign(12, CharacterStat.Strength, 49, 4),
        ]);

        var exitCode = Run("play Observer", "spend-stat-point str 0.2");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: spend-stat-point str 0.2: failed, no stat point reassign sync in 0.2 s"));
    }

    [Test]
    public void Spend_stat_point_fails_when_no_character_is_in_the_world()
    {
        var exitCode = Run("spend-stat-point str");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 1: spend-stat-point str: failed, no character is in the world, use play first"));
        Assert.That(Connection.Sent.OfType<SpendStatPointCommand>(), Is.Empty);
    }

    [TestCase("luk")]
    [TestCase("STR")]
    [TestCase("hp")]
    public void Spend_stat_point_of_a_name_that_is_not_a_base_stat_fails_at_its_line(string name)
    {
        var exitCode = Run($"spend-stat-point {name}");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain($"line 1: spend-stat-point {name}: failed, '{name}' is not str, agi, con, spr or acc"));
    }

    private static CharacterAttributesChangedEvent Reassign(uint worldId, CharacterStat stat, int baseValue,
        int statPoints)
    {
        return new CharacterAttributesChangedEvent(worldId, AttributeChangeReason.PointReassign,
            new ChangedAttributes
            {
                StatPoints = statPoints,
                BaseStats = new Dictionary<CharacterStat, int> { [stat] = baseValue },
            });
    }
}
