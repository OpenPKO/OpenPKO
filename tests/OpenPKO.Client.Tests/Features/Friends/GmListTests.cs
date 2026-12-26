using NUnit.Framework;
using OpenPKO.Client.Features.Friends;
using OpenPKO.Client.Messages.Friends.Data;

namespace OpenPKO.Client.Tests.Features.Friends;

public class GmListTests
{
    private static readonly GmListMember Gm1 = new GmListMember(7, "GM1", true);

    private static readonly GmListMember Gm2 = new GmListMember(9, "GM2", false);

    private GmList _gmList;

    [SetUp]
    public void CreateList()
    {
        _gmList = new GmList();
    }

    [Test]
    public void A_replace_drops_the_old_members()
    {
        _gmList.TryAdd(Gm2);

        _gmList.Replace([Gm1]);

        Assert.That(_gmList.Remove(Gm2.CharacterId), Is.Null);
        Assert.That(_gmList.Remove(Gm1.CharacterId), Is.EqualTo(Gm1));
    }

    [Test]
    public void A_try_add_of_a_new_gm_adds_it()
    {
        Assert.That(_gmList.TryAdd(Gm1), Is.True);
        Assert.That(_gmList.Remove(Gm1.CharacterId), Is.EqualTo(Gm1));
    }

    [Test]
    public void A_try_add_of_a_listed_gm_fails_and_keeps_the_listed_gm()
    {
        _gmList.Replace([Gm2]);

        Assert.That(_gmList.TryAdd(Gm2 with { IsOnline = true }), Is.False);
        Assert.That(_gmList.Remove(Gm2.CharacterId), Is.EqualTo(Gm2));
    }

    [Test]
    public void A_remove_gives_the_removed_gm_once()
    {
        _gmList.Replace([Gm1, Gm2]);

        Assert.That(_gmList.Remove(Gm1.CharacterId), Is.EqualTo(Gm1));
        Assert.That(_gmList.Remove(Gm1.CharacterId), Is.Null);
        Assert.That(_gmList.Remove(Gm2.CharacterId), Is.EqualTo(Gm2));
    }

    [Test]
    public void A_remove_of_an_unknown_gm_gives_nothing()
    {
        Assert.That(_gmList.Remove(Gm1.CharacterId), Is.Null);
    }

    [Test]
    public void An_online_state_change_gives_and_keeps_the_changed_gm()
    {
        _gmList.Replace([Gm2]);

        Assert.That(_gmList.ChangeOnlineState(Gm2.CharacterId, true), Is.EqualTo(Gm2 with { IsOnline = true }));
        Assert.That(_gmList.Remove(Gm2.CharacterId), Is.EqualTo(Gm2 with { IsOnline = true }));
    }

    [Test]
    public void An_online_state_change_of_an_unknown_gm_gives_nothing()
    {
        Assert.That(_gmList.ChangeOnlineState(Gm1.CharacterId, false), Is.Null);
    }
}
