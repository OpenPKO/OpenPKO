using Top.Client.Messages.Stall.Commands;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Stall;

public record StallSetupStep(LocalizedText? Failure = null, SetUpStallCommand? Command = null)
{
    public static readonly StallSetupStep None = new();
}
