using System.Collections.Generic;
using NUnit.Framework;
using OpenPKO.Client.Features.Bank;
using OpenPKO.Client.Messages.Bank.Commands;
using OpenPKO.Client.Messages.Bank.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Tests.Features.Bank;

public class BankSessionTests
{
    private const uint PlayerId = 12;

    private const int SwordId = 289;

    private static readonly BankChangedEvent Opened = new(new BagSync(24, [new BagSlot(0, BuildSword())]));

    private static readonly BankChangedEvent Moved = new(new BagSync(null, [new BagSlot(3, BuildSword())])
    {
        Type = BagSyncType.Bank,
    });

    [Test]
    public void An_initial_sync_opens_the_bank_with_its_contents()
    {
        var bank = new BankSession();

        Assert.That(bank.Change(Opened), Is.True);
        Assert.That(bank.IsOpen, Is.True);
        Assert.That(bank.Storage.Capacity, Is.EqualTo(24));
        Assert.That(bank.Storage.Slots[0]?.ItemId, Is.EqualTo(SwordId));
    }

    [Test]
    public void Another_sync_changes_the_named_slots_and_opens_nothing()
    {
        var bank = new BankSession();

        Assert.That(bank.Change(Moved), Is.False);
        Assert.That(bank.IsOpen, Is.False);

        bank.Change(Opened);

        Assert.That(bank.Change(Moved), Is.False);
        Assert.That(bank.IsOpen, Is.True);
        Assert.That(bank.Storage.UsedSlotCount, Is.EqualTo(2));
    }

    [Test]
    public void A_close_sends_the_bank_close_one_time()
    {
        var bank = new BankSession();

        bank.Change(Opened);

        Assert.That(bank.Close(PlayerId), Is.EqualTo(new CloseBankCommand(PlayerId)));
        Assert.That(bank.IsOpen, Is.False);
        Assert.That(bank.Close(PlayerId), Is.Null);
    }

    [Test]
    public void A_bank_that_the_server_closed_sends_no_close()
    {
        var bank = new BankSession();

        bank.Change(Opened);
        bank.CloseWithoutCommand();

        Assert.That(bank.IsOpen, Is.False);
        Assert.That(bank.Close(PlayerId), Is.Null);
    }

    [Test]
    public void A_bank_that_opens_again_sends_the_next_close()
    {
        var bank = new BankSession();

        bank.Change(Opened);
        bank.Close(PlayerId);
        bank.Change(Opened);

        Assert.That(bank.Close(PlayerId), Is.EqualTo(new CloseBankCommand(PlayerId)));
    }

    private static BagItem BuildSword()
    {
        return new BagItem(SwordId, 0, 1, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }
}
