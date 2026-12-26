using System;
using System.Linq;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Features.Skills.Steps;

public class UpgradeSkillStep(int skillId, TimeSpan timeLimit) : IParsableStep<UpgradeSkillStep>
{
    public static string Usage => "upgrade-skill <skill id> [timeout]";

    public static string Description => "ask for one more level of the skill and wait for the skill bag change";

    public static UpgradeSkillStep Parse(StepArguments arguments)
    {
        return new UpgradeSkillStep(arguments.ReadSkillId(0), arguments.ReadTimeLimit(1));
    }

    public StepResult Run(ScenarioSession session)
    {
        var worldId = session.GetState<PlayState>().RequireCharacter().WorldId;

        session.Events.RemoveAll(serverEvent => IsUpgradeReply(serverEvent, worldId));
        session.Send(new UpgradeSkillCommand(skillId));

        IServerEvent? reply = null;

        session.WaitUntil(timeLimit, $"skill bag change of skill {skillId}",
            () => (reply = session.Events.Take(serverEvent => IsUpgradeReply(serverEvent, worldId))) != null);

        var skill = ((SkillBagChangedEvent)reply!).Skills.First(changed => changed.Id == skillId);

        return StepResult.Done($"skill {skillId} is at level {skill.Level}");
    }

    private bool IsUpgradeReply(IServerEvent serverEvent, uint worldId)
    {
        return serverEvent is SkillBagChangedEvent changed && changed.WorldId == worldId &&
               changed.SyncType == SkillBagSyncType.Modify && changed.Skills.Any(skill => skill.Id == skillId);
    }
}
