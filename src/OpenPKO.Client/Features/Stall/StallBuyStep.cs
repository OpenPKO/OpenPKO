using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Stall;

public record StallBuyStep(LocalizedText? Failure = null, BuyStallItemCommand? Command = null);
