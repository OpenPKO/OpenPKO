using System;
using Top.Client.Cli.Core;
using Top.Client.Cli.Features.Play;

namespace Top.Client.Cli.Features.Chat.Steps;

public class SayStep(string text) : IParsableStep<SayStep>
{
    public static string Usage => "say <text...>";

    public static string Description => "say the rest of the line in local chat, also a GM command";

    public static SayStep Parse(StepArguments arguments)
    {
        return new SayStep(arguments.ReadText(0));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        var wait = session.GetState<ChatState>().SayAfterInterval(session, text);

        return StepResult.Done(wait > TimeSpan.Zero
            ? $"said the line after {ValueText.FromSeconds(wait)} for the say interval"
            : "said the line");
    }
}
