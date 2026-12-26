using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Tests.Features.Guild;

public class GuildMemberListTests
{
    private static readonly GuildHeader Crew = new GuildHeader(5, "Crew", 12);

    private static readonly GuildMember Leader =
        new GuildMember(12, "T1", "Champion", 40, true, GuildPermissions.Speak | GuildPermissions.LeaderMark);

    private static readonly GuildMember Anne = new GuildMember(4, "Anne", "Cleric", 30, false, GuildPermissions.Speak);

    private GuildMemberList _list;

    [SetUp]
    public void CreateList()
    {
        _list = new GuildMemberList();
    }

    [Test]
    public void A_new_list_has_no_guild_and_no_members()
    {
        Assert.That(_list.Header, Is.Null);
        Assert.That(_list.Members, Is.Empty);
    }

    [Test]
    public void A_start_in_three_packets_gives_one_list_after_the_last_packet()
    {
        var first = Members(20, 100);
        var second = Members(20, 200);
        var third = Members(4, 300);

        var isFirstApplied = _list.ReceivePage(new GuildMemberPageReceivedEvent(0, Crew, first, false));
        var isSecondApplied = _list.ReceivePage(new GuildMemberPageReceivedEvent(1, null, second, false));

        Assert.That(isFirstApplied, Is.False);
        Assert.That(isSecondApplied, Is.False);
        Assert.That(_list.Members, Is.Empty);
        Assert.That(_list.Header, Is.Null);

        var isThirdApplied = _list.ReceivePage(new GuildMemberPageReceivedEvent(2, null, third, true));

        Assert.That(isThirdApplied, Is.True);
        Assert.That(_list.Header, Is.EqualTo(Crew));
        Assert.That(_list.Members, Is.EqualTo(first.Concat(second).Concat(third)));
    }

    [Test]
    public void A_start_keeps_the_last_list_until_its_last_packet()
    {
        Start(Leader);

        _list.ReceivePage(new GuildMemberPageReceivedEvent(0, Crew, Members(20, 100), false));

        Assert.That(_list.Members, Is.EqualTo(new[] { Leader }));
    }

    [Test]
    public void A_start_with_no_guild_after_a_start_with_a_guild_gives_an_empty_list()
    {
        Start(Leader, Anne);

        var isApplied = _list.ReceivePage(new GuildMemberPageReceivedEvent(0, null, [], true));

        Assert.That(isApplied, Is.True);
        Assert.That(_list.Header, Is.Null);
        Assert.That(_list.Members, Is.Empty);
    }

    [Test]
    public void A_later_page_with_no_first_page_changes_nothing()
    {
        var isApplied = _list.ReceivePage(new GuildMemberPageReceivedEvent(1, null, [Anne], true));

        Assert.That(isApplied, Is.False);
        Assert.That(_list.Members, Is.Empty);
    }

    [Test]
    public void An_add_puts_the_member_in_the_list()
    {
        Start(Leader);

        var isAdded = _list.Add(Anne);

        Assert.That(isAdded, Is.True);
        Assert.That(_list.Members, Is.EqualTo(new[] { Leader, Anne }));
    }

    [Test]
    public void An_add_of_a_member_that_is_in_the_list_changes_nothing()
    {
        Start(Leader, Anne);

        var isAdded = _list.Add(Anne with { Level = 50, IsOnline = true });

        Assert.That(isAdded, Is.False);
        Assert.That(_list.Members, Is.EqualTo(new[] { Leader, Anne }));
    }

    [Test]
    public void A_delete_removes_the_member()
    {
        Start(Leader, Anne);

        var isRemoved = _list.Remove(Anne.CharacterId);

        Assert.That(isRemoved, Is.True);
        Assert.That(_list.Members, Is.EqualTo(new[] { Leader }));
    }

    [Test]
    public void A_delete_of_a_member_that_is_not_in_the_list_changes_nothing()
    {
        Start(Leader);

        Assert.That(_list.Remove(Anne.CharacterId), Is.False);
        Assert.That(_list.Members, Is.EqualTo(new[] { Leader }));
    }

    [Test]
    public void An_online_and_an_offline_change_only_that_member()
    {
        Start(Leader, Anne);

        _list.ChangeOnline(Anne.CharacterId, true);

        Assert.That(_list.Members, Is.EqualTo(new[] { Leader, Anne with { IsOnline = true } }));

        _list.ChangeOnline(Leader.CharacterId, false);

        Assert.That(_list.Members,
            Is.EqualTo(new[] { Leader with { IsOnline = false }, Anne with { IsOnline = true } }));
    }

    [Test]
    public void A_permission_change_changes_only_that_member()
    {
        Start(Leader, Anne);

        var isChanged = _list.ChangePermission(Anne.CharacterId, GuildPermissions.Speak | GuildPermissions.Recruit);

        Assert.That(isChanged, Is.True);
        Assert.That(_list.Members, Is.EqualTo(new[]
        {
            Leader, Anne with { Permission = GuildPermissions.Speak | GuildPermissions.Recruit }
        }));
    }

    [Test]
    public void A_change_of_a_member_that_is_not_in_the_list_changes_nothing()
    {
        Start(Leader);

        Assert.That(_list.ChangeOnline(Anne.CharacterId, true), Is.False);
        Assert.That(_list.ChangePermission(Anne.CharacterId, GuildPermissions.Kick), Is.False);
        Assert.That(_list.Members, Is.EqualTo(new[] { Leader }));
    }

    [Test]
    public void A_stop_empties_the_list()
    {
        Start(Leader, Anne);

        _list.Clear();

        Assert.That(_list.Header, Is.Null);
        Assert.That(_list.Members, Is.Empty);
    }

    [Test]
    public void A_stop_drops_a_start_that_is_not_complete()
    {
        _list.ReceivePage(new GuildMemberPageReceivedEvent(0, Crew, Members(20, 100), false));

        _list.Clear();
        var isApplied = _list.ReceivePage(new GuildMemberPageReceivedEvent(1, null, [Anne], true));

        Assert.That(isApplied, Is.False);
        Assert.That(_list.Members, Is.Empty);
    }

    [Test]
    public void The_leader_is_the_member_with_the_leader_id_of_the_header()
    {
        Start(Leader, Anne);

        Assert.That(_list.IsLeader(Leader.CharacterId), Is.True);
        Assert.That(_list.IsLeader(Anne.CharacterId), Is.False);
    }

    [Test]
    public void The_online_count_counts_the_online_members()
    {
        Start(Leader, Anne, Anne with { CharacterId = 9, IsOnline = true });

        Assert.That(_list.OnlineCount, Is.EqualTo(2));
    }

    private void Start(params GuildMember[] members)
    {
        _list.ReceivePage(new GuildMemberPageReceivedEvent(0, Crew, members, true));
    }

    private static GuildMember[] Members(int count, uint firstId)
    {
        return Enumerable.Range(0, count)
            .Select(index => new GuildMember(firstId + (uint)index, $"Member{firstId + index}", "Cleric", 10, true,
                GuildPermissions.Speak))
            .ToArray();
    }
}
