using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Guild.Commands;

namespace OpenPKO.Client.Cli.Features.Guild.Steps;

public class ApplyToGuildStep(int guildId) : IParsableStep<ApplyToGuildStep>
{
    public static string Usage => "guild-apply <guild id>";

    public static string Description => "apply to the guild with that id. Does not wait";

    public static ApplyToGuildStep Parse(StepArguments arguments)
    {
        return new ApplyToGuildStep(arguments.ReadNumber(0, int.MaxValue, "guild id"));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        session.Send(new ApplyToGuildCommand(guildId));

        return StepResult.Done($"applied to the guild {guildId}");
    }
}
