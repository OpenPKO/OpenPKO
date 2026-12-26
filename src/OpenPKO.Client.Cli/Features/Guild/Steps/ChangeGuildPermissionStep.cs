using System;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Cli.Features.Guild.Steps;

public class ChangeGuildPermissionStep(string memberName, GuildPermissions permission, TimeSpan timeLimit)
    : IParsableStep<ChangeGuildPermissionStep>
{
    public static string Usage => "guild-permission <name> <bits> [timeout]";

    public static string Description =>
        "set the permission bits of the guild member, such as 33 or 0x21, and wait for the 5031 reply";

    public static ChangeGuildPermissionStep Parse(StepArguments arguments)
    {
        return new ChangeGuildPermissionStep(arguments.ReadText(0), (GuildPermissions)arguments.ReadBitField(1),
            arguments.ReadTimeLimit(2));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        var member = session.GetState<GuildState>().RequireMember(memberName);

        session.Events.RemoveAll(serverEvent =>
            serverEvent is GuildMemberPermissionChangedEvent changed && changed.CharacterId == member.CharacterId);
        session.Send(new ChangeGuildPermissionCommand(member.CharacterId, permission));
        session.WaitUntil(timeLimit, nameof(GuildMemberPermissionChangedEvent), () =>
            session.Events.Take(serverEvent => serverEvent is GuildMemberPermissionChangedEvent changed &&
                changed.CharacterId == member.CharacterId) != null);

        return StepResult.Done($"set the permission of {memberName} to 0x{(uint)permission:X}");
    }
}
