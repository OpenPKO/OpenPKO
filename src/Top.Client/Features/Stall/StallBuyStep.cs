using Top.Client.Messages.Stall.Commands;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Stall;

public record StallBuyStep(LocalizedText? Failure = null, BuyStallItemCommand? Command = null);
