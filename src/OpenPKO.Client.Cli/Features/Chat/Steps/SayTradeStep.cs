using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Chat.Commands;

namespace OpenPKO.Client.Cli.Features.Chat.Steps;

public class SayTradeStep(string text) : IParsableStep<SayTradeStep>
{
    public static string Usage => "say-trade <text...>";

    public static string Description => "say the rest of the line in Trade chat";

    public static SayTradeStep Parse(StepArguments arguments)
    {
        return new SayTradeStep(arguments.ReadText(0));
    }

    public StepResult Run(ScenarioSession session)
    {
        session.GetState<PlayState>().RequireCharacter();

        session.Send(new SendTradeMessageCommand(text));

        return StepResult.Done("said the line in Trade");
    }
}
