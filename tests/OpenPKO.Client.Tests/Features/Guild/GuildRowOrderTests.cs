using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Guild;

namespace OpenPKO.Client.Tests.Features.Guild;

public class GuildRowOrderTests
{
    private static readonly GuildRow Leader = new GuildRow(1, "Wade", "Voyager", 40, false, true, false);

    private static readonly GuildRow Coral = new GuildRow(2, "coral", "Cleric", 58, true, false, false);

    private static readonly GuildRow Ayla = new GuildRow(3, "Ayla", "Sharpshooter", 55, true, false, false);

    private static readonly GuildRow Vex = new GuildRow(4, "Vex", "Crusader", 60, false, false, false);

    private static readonly GuildRow Pip = new GuildRow(5, "Pip", "Cleric", 9, false, false, false);

    private static readonly GuildRow[] Rows = [Pip, Vex, Ayla, Coral, Leader];

    [Test]
    public void The_fixed_order_is_the_leader_then_the_online_then_the_offline_members_by_level()
    {
        Assert.That(GuildRowOrder.Fixed.Sort(Rows), Is.EqualTo(new[] { Leader, Coral, Ayla, Vex, Pip }));
    }

    [Test]
    public void A_sort_by_name_puts_a_first_and_ignores_the_case()
    {
        var order = GuildRowOrder.Fixed.Toggle(GuildSortColumn.Name);

        Assert.That(order.Sort(Rows), Is.EqualTo(new[] { Ayla, Coral, Pip, Vex, Leader }));
    }

    [Test]
    public void A_sort_by_level_puts_the_highest_first()
    {
        var order = GuildRowOrder.Fixed.Toggle(GuildSortColumn.Level);

        Assert.That(order.Sort(Rows), Is.EqualTo(new[] { Vex, Coral, Ayla, Leader, Pip }));
    }

    [Test]
    public void A_sort_by_job_puts_rows_with_the_same_job_in_the_order_of_the_name()
    {
        var order = GuildRowOrder.Fixed.Toggle(GuildSortColumn.Job);

        Assert.That(order.Sort(Rows), Is.EqualTo(new[] { Coral, Pip, Vex, Ayla, Leader }));
    }

    [Test]
    public void A_second_click_on_the_same_column_turns_the_order()
    {
        var order = GuildRowOrder.Fixed.Toggle(GuildSortColumn.Name).Toggle(GuildSortColumn.Name);

        Assert.That(order.IsDescending, Is.True);
        Assert.That(order.Sort(Rows).Select(row => row.Name), Is.EqualTo(new[] { "Wade", "Vex", "Pip", "coral", "Ayla" }));
    }

    [Test]
    public void A_click_on_a_second_column_starts_in_the_order_of_that_column()
    {
        var order = GuildRowOrder.Fixed.Toggle(GuildSortColumn.Level).Toggle(GuildSortColumn.Level)
            .Toggle(GuildSortColumn.Name);

        Assert.That(order, Is.EqualTo(new GuildRowOrder(GuildSortColumn.Name, false)));
    }
}
