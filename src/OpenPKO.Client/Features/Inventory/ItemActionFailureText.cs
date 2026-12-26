using System.Collections.Generic;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Inventory;

public static class ItemActionFailureText
{
    public static LocalizedText Describe(ItemActionFailure failure)
    {
        return failure switch
        {
            ItemActionFailure.ItemMissing => new LocalizedText("error.item.item-missing"),
            ItemActionFailure.BagFull => new LocalizedText("error.item.bag-full"),
            ItemActionFailure.CannotUse => new LocalizedText("error.item.cannot-use"),
            ItemActionFailure.CannotPickUp => new LocalizedText("error.item.cannot-pick-up"),
            ItemActionFailure.CannotThrow => new LocalizedText("error.item.cannot-throw"),
            ItemActionFailure.CannotDelete => new LocalizedText("error.item.cannot-delete"),
            ItemActionFailure.BagLocked => new LocalizedText("error.item.bag-locked"),
            ItemActionFailure.TooFar => new LocalizedText("error.item.too-far"),
            ItemActionFailure.LevelTooLow => new LocalizedText("error.item.level-too-low"),
            ItemActionFailure.JobMismatched => new LocalizedText("error.item.job-mismatched"),
            ItemActionFailure.WrongState => new LocalizedText("error.item.wrong-state"),
            ItemActionFailure.Protected => new LocalizedText("error.item.protected"),
            ItemActionFailure.WrongArea => new LocalizedText("error.item.wrong-area"),
            ItemActionFailure.WrongBody => new LocalizedText("error.item.wrong-body"),
            ItemActionFailure.WrongType => new LocalizedText("error.item.wrong-type"),
            ItemActionFailure.Invalid => new LocalizedText("error.item.invalid"),
            ItemActionFailure.OutOfBagRange => new LocalizedText("error.item.out-of-bag-range"),
            ItemActionFailure.Expired => new LocalizedText("error.item.expired"),
            _ => new LocalizedText("error.item.unknown",
                new Dictionary<string, object> { ["code"] = (int)failure }),
        };
    }
}
