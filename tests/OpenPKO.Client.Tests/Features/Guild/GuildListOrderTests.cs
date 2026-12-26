using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Tests.Features.Guild;

public class GuildListOrderTests
{
    private static readonly GuildListRow BlackSails = new GuildListRow(1, "Black Sails", "Yarr", "Vex", 78);

    private static readonly GuildListRow IronTide = new GuildListRow(2, "Iron Tide", "Steel", "Halvard", 64);

    private static readonly GuildListRow CoralCrown = new GuildListRow(3, "Coral Crown", "Sea", "Nerissa", 64);

    private static readonly GuildListRow[] Guilds = [IronTide, CoralCrown, BlackSails];

    [Test]
    public void The_opening_order_puts_the_largest_guild_first_and_equal_sizes_in_the_order_of_the_name()
    {
        Assert.That(Names(GuildListOrder.Opening), Is.EqualTo(new[] { "Black Sails", "Coral Crown", "Iron Tide" }));
    }

    [Test]
    public void A_click_on_the_guild_heading_sorts_by_the_name_from_A()
    {
        var order = GuildListOrder.Opening.Toggle(GuildListColumn.GuildName);

        Assert.That(Names(order), Is.EqualTo(new[] { "Black Sails", "Coral Crown", "Iron Tide" }));
        Assert.That(order.IsDescending, Is.False);
    }

    [Test]
    public void A_second_click_on_the_same_heading_turns_the_order()
    {
        var order = GuildListOrder.Opening.Toggle(GuildListColumn.LeaderName);

        Assert.That(Names(order), Is.EqualTo(new[] { "Iron Tide", "Coral Crown", "Black Sails" }));
        Assert.That(Names(order.Toggle(GuildListColumn.LeaderName)),
            Is.EqualTo(new[] { "Black Sails", "Coral Crown", "Iron Tide" }));
    }

    [Test]
    public void A_click_on_the_members_heading_after_a_different_column_puts_the_largest_guild_first()
    {
        var order = GuildListOrder.Opening.Toggle(GuildListColumn.GuildName).Toggle(GuildListColumn.MemberCount);

        Assert.That(Names(order).First(), Is.EqualTo("Black Sails"));
        Assert.That(order.IsDescending, Is.True);
    }

    private static string[] Names(GuildListOrder order)
    {
        return order.Sort(Guilds).Select(guild => guild.GuildName).ToArray();
    }
}
