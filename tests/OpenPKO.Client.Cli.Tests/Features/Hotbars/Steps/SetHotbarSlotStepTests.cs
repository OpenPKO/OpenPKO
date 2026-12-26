using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Cli.Tests.Features.Hotbars.Steps;

public class SetHotbarSlotStepTests : ScenarioTest
{
    [Test]
    public void Set_hotbar_slot_sends_the_slot_with_the_id_of_the_character_and_waits_for_nothing()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "set-hotbar-slot 35 2 475");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var sent = Connection.Sent.OfType<SetHotbarSlotCommand>().Single();
        Assert.That(sent.WorldId, Is.EqualTo(PlayerId));
        Assert.That(sent.Index, Is.EqualTo(35));
        Assert.That(sent.Slot, Is.EqualTo(new HotbarSlot(HotbarSlotType.FightSkill, 475)));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: set-hotbar-slot 35 2 475: done, slot 35 holds type 2 with grid id 475"));
    }

    [Test]
    public void Set_hotbar_slot_fails_when_no_character_is_in_the_world()
    {
        var exitCode = Run("set-hotbar-slot 0 0 0");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 1: set-hotbar-slot 0 0 0: failed, no character is in the world, use play first"));
        Assert.That(Connection.Sent.OfType<SetHotbarSlotCommand>(), Is.Empty);
    }

    [TestCase("36 2 475", "'36' is not a slot index from 0 to 35")]
    [TestCase("-1 2 475", "'-1' is not a slot index from 0 to 35")]
    [TestCase("0 5 475", "'5' is not a slot type from 0 to 4")]
    [TestCase("0 2 32768", "'32768' is not a grid id from 0 to 32767")]
    [TestCase("0 2 slash", "'slash' is not a grid id from 0 to 32767")]
    public void Set_hotbar_slot_of_a_value_out_of_its_range_fails_at_its_line(string values, string reason)
    {
        var exitCode = Run($"set-hotbar-slot {values}");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain($"line 1: set-hotbar-slot {values}: failed, {reason}"));
    }
}
