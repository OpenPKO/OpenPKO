using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Inventory;

public record ItemExpiry(LocalizedText Text, ItemExpiryStage Stage);
