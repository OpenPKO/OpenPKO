using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Trade;

public record TradeOutcome(LocalizedText? BagWarning, LocalizedText Result);
