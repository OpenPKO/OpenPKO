using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Tests.Features.Guild;

public class GuildListTests
{
    private GuildList _list;

    [SetUp]
    public void CreateList()
    {
        _list = new GuildList();
    }

    [Test]
    public void A_list_of_44_guilds_is_complete_only_after_the_last_of_three_pages()
    {
        var isFirstComplete = _list.ReceivePage(new GuildListPageReceivedEvent(Guilds(20, 100), false));
        var isSecondComplete = _list.ReceivePage(new GuildListPageReceivedEvent(Guilds(20, 200), false));
        var isThirdComplete = _list.ReceivePage(new GuildListPageReceivedEvent(Guilds(4, 300), true));

        Assert.That(isFirstComplete, Is.False);
        Assert.That(isSecondComplete, Is.False);
        Assert.That(isThirdComplete, Is.True);
        Assert.That(_list.Guilds, Has.Count.EqualTo(44));
    }

    [Test]
    public void A_last_page_with_no_guilds_gives_a_complete_empty_list()
    {
        var isComplete = _list.ReceivePage(new GuildListPageReceivedEvent([], true));

        Assert.That(isComplete, Is.True);
        Assert.That(_list.Guilds, Is.Empty);
    }

    [Test]
    public void A_first_page_after_a_complete_list_starts_a_new_list()
    {
        _list.ReceivePage(new GuildListPageReceivedEvent(Guilds(4, 100), true));

        _list.ReceivePage(new GuildListPageReceivedEvent(Guilds(20, 200), false));
        _list.ReceivePage(new GuildListPageReceivedEvent(Guilds(2, 300), true));

        Assert.That(_list.Guilds.Select(guild => guild.GuildId),
            Is.EqualTo(Enumerable.Range(200, 20).Concat([300, 301])));
    }

    [Test]
    public void A_list_keeps_the_last_complete_list_while_a_new_list_arrives()
    {
        _list.ReceivePage(new GuildListPageReceivedEvent(Guilds(4, 100), true));

        _list.ReceivePage(new GuildListPageReceivedEvent(Guilds(20, 200), false));

        Assert.That(_list.Guilds.Select(guild => guild.GuildId), Is.EqualTo(new[] { 100, 101, 102, 103 }));
    }

    private static List<GuildListRow> Guilds(int count, int firstId)
    {
        return Enumerable.Range(firstId, count)
            .Select(id => new GuildListRow(id, $"Guild{id}", "Yarr", "T1", 1))
            .ToList();
    }
}
