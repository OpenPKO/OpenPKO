using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Stall;

public record StallSetupStep(LocalizedText? Failure = null, SetUpStallCommand? Command = null)
{
    public static readonly StallSetupStep None = new();
}
