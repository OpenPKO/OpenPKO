using System;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Tests.Features.Inventory;

public class ItemActionFailureTextTests
{
    [Test]
    public void Each_failure_the_server_can_report_has_its_own_key()
    {
        var keys = Enum.GetValues<ItemActionFailure>().Select(failure => ItemActionFailureText.Describe(failure).Key)
            .ToList();

        Assert.That(keys, Is.Unique);
        Assert.That(keys, Has.None.EqualTo(ItemActionFailureText.Describe((ItemActionFailure)99).Key));
        Assert.That(keys, Has.All.StartWith("error.item."));
    }

    [Test]
    public void A_failure_the_client_does_not_know_gives_its_code()
    {
        var text = ItemActionFailureText.Describe((ItemActionFailure)99);

        Assert.That(text.Key, Is.EqualTo("error.item.unknown"));
        Assert.That(text.Arguments, Contains.Key("code").WithValue(99));
    }
}
