using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Chat.Commands;

namespace OpenPKO.Client.Cli.Features.Chat.Steps;

public class PrivateMessageStep(string targetName, string text) : IParsableStep<PrivateMessageStep>
{
    public static string Usage => "pm <name> <text...>";

    public static string Description => "say the rest of the line to one player in a private message";

    public static PrivateMessageStep Parse(StepArguments arguments)
    {
        return new PrivateMessageStep(arguments.ReadText(0), arguments.ReadText(1));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        session.Send(new SendPrivateMessageCommand(targetName, text));

        return StepResult.Done($"said the line to {targetName}");
    }
}
