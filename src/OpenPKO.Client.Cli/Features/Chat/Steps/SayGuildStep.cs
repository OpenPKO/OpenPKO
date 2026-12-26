using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Chat.Commands;

namespace OpenPKO.Client.Cli.Features.Chat.Steps;

public class SayGuildStep(string text) : IParsableStep<SayGuildStep>
{
    public static string Usage => "say-guild <text...>";

    public static string Description => "say the rest of the line in Guild chat";

    public static SayGuildStep Parse(StepArguments arguments)
    {
        return new SayGuildStep(arguments.ReadText(0));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        session.Send(new SendGuildMessageCommand(text));

        return StepResult.Done("said the line in Guild");
    }
}
