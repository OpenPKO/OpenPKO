using Top.Client.Cli.Core;
using Top.Client.Cli.Features.Play;
using Top.Client.Messages.Chat.Commands;

namespace Top.Client.Cli.Features.Chat.Steps;

public class SayPartyStep(string text) : IParsableStep<SayPartyStep>
{
    public static string Usage => "say-party <text...>";

    public static string Description => "say the rest of the line in Party chat";

    public static SayPartyStep Parse(StepArguments arguments)
    {
        return new SayPartyStep(arguments.ReadText(0));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        session.Send(new SendPartyMessageCommand(text));

        return StepResult.Done("said the line in Party");
    }
}
