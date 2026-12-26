using Top.Client.Cli.Core;
using Top.Client.Cli.Features.Play;
using Top.Client.Messages.Chat.Commands;

namespace Top.Client.Cli.Features.Chat.Steps;

public class SayWorldStep(string text) : IParsableStep<SayWorldStep>
{
    public static string Usage => "say-world <text...>";

    public static string Description => "say the rest of the line in World chat";

    public static SayWorldStep Parse(StepArguments arguments)
    {
        return new SayWorldStep(arguments.ReadText(0));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        session.Send(new SendWorldMessageCommand(text));

        return StepResult.Done("said the line in World");
    }
}
