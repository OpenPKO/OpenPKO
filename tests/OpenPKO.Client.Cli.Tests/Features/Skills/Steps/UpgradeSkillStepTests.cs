using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Skills.Steps;

public class UpgradeSkillStepTests : ScenarioTest
{
    [Test]
    public void Upgrade_skill_sends_the_upgrade_and_ends_at_the_skill_bag_change_of_the_skill()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<UpgradeSkillCommand>(command =>
            [SkillBagChange(PlayerId, SkillBagSyncType.Modify, command.SkillId, 4)]);

        var exitCode = Run("play Observer", "upgrade-skill 87");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<UpgradeSkillCommand>().Single().SkillId, Is.EqualTo(87));
        Assert.That(Output.ToString(), Does.Contain("line 2: upgrade-skill 87: done, skill 87 is at level 4"));
    }

    [Test]
    public void Upgrade_skill_does_not_end_at_an_add_or_at_a_change_of_another_skill_or_character()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<UpgradeSkillCommand>(_ =>
        [
            SkillBagChange(PlayerId, SkillBagSyncType.Add, 87, 1),
            SkillBagChange(PlayerId, SkillBagSyncType.Modify, 65, 2),
            SkillBagChange(12, SkillBagSyncType.Modify, 87, 4),
        ]);

        var exitCode = Run("play Observer", "upgrade-skill 87 0.2");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: upgrade-skill 87 0.2: failed, no skill bag change of skill 87 in 0.2 s"));
    }

    [Test]
    public void Upgrade_skill_fails_when_no_character_is_in_the_world()
    {
        var exitCode = Run("upgrade-skill 87");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 1: upgrade-skill 87: failed, no character is in the world, use play first"));
        Assert.That(Connection.Sent.OfType<UpgradeSkillCommand>(), Is.Empty);
    }

    [TestCase("0")]
    [TestCase("-3")]
    [TestCase("32768")]
    [TestCase("slash")]
    public void Upgrade_skill_of_a_value_that_is_not_a_skill_id_fails_at_its_line(string skillId)
    {
        var exitCode = Run($"upgrade-skill {skillId}");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain($"line 1: upgrade-skill {skillId}: failed, '{skillId}' is not a skill id from 1 to 32767"));
    }

    private static SkillBagChangedEvent SkillBagChange(uint worldId, SkillBagSyncType syncType, int skillId,
        int level)
    {
        return new SkillBagChangedEvent(worldId, syncType, 28,
            [new BagSkill(skillId, true, level, 10, 0, 0, 3f, CastArea.None)]);
    }
}
