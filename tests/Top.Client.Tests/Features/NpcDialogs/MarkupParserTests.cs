using System.Numerics;
using NUnit.Framework;
using Top.Client.Features.NpcDialogs;

namespace Top.Client.Tests.Features.NpcDialogs;

public class MarkupParserTests
{
    [Test]
    public void Text_with_no_tags_is_one_plain_part()
    {
        Assert.That(MarkupParser.Parse("Feeling unwell?"), Is.EqualTo(new[] { Plain("Feeling unwell?") }));
    }

    [Test]
    public void Empty_text_has_no_parts()
    {
        Assert.That(MarkupParser.Parse(string.Empty), Is.Empty);
    }

    [Test]
    public void Each_colour_tag_marks_its_text_with_its_kind()
    {
        var parts = MarkupParser.Parse("<bAnne><pThundoria Bank><yBottles><rWolves><gMaybe>");

        Assert.That(parts, Is.EqualTo(new[]
        {
            new MarkupPart(MarkupPartKind.Npc, "Anne"),
            new MarkupPart(MarkupPartKind.Place, "Thundoria Bank"),
            new MarkupPart(MarkupPartKind.Item, "Bottles"),
            new MarkupPart(MarkupPartKind.Target, "Wolves"),
            new MarkupPart(MarkupPartKind.Muted, "Maybe")
        }));
    }

    [Test]
    public void New_line_and_indent_tags_are_their_own_parts()
    {
        var parts = MarkupParser.Parse(
            "<t>I want you to kill 10 <rBattle Tortoises> for me!<n><t>I will reward you greatly.");

        Assert.That(parts, Is.EqualTo(new[]
        {
            new MarkupPart(MarkupPartKind.Indent),
            Plain("I want you to kill 10 "),
            new MarkupPart(MarkupPartKind.Target, "Battle Tortoises"),
            Plain(" for me!"),
            new MarkupPart(MarkupPartKind.NewLine),
            new MarkupPart(MarkupPartKind.Indent),
            Plain("I will reward you greatly.")
        }));
    }

    [Test]
    public void A_link_tag_with_coordinates_is_a_link_with_its_label_and_point()
    {
        var parts = MarkupParser.Parse("Collect 3 <yMedicated Grass> and return to <bAdmiral Nic> at <j(865, 3648)>.");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("Collect 3 "),
            new MarkupPart(MarkupPartKind.Item, "Medicated Grass"),
            Plain(" and return to "),
            new MarkupPart(MarkupPartKind.Npc, "Admiral Nic"),
            Plain(" at "),
            new MarkupPart(MarkupPartKind.Link, "(865, 3648)", new Vector2(865f, 3648f)),
            Plain(".")
        }));
    }

    [Test]
    public void A_link_label_keeps_the_place_name_before_the_coordinates()
    {
        Assert.That(MarkupParser.Parse("<jDream Island(296,494)>"),
            Is.EqualTo(new[] { new MarkupPart(MarkupPartKind.Link, "Dream Island(296,494)", new Vector2(296f, 494f)) }));
    }

    [Test]
    public void A_link_allows_a_space_before_the_comma()
    {
        Assert.That(MarkupParser.Parse("<j(1164 ,305)>"),
            Is.EqualTo(new[] { new MarkupPart(MarkupPartKind.Link, "(1164 ,305)", new Vector2(1164f, 305f)) }));
    }

    [Test]
    public void A_link_tag_without_valid_coordinates_is_place_text()
    {
        Assert.That(MarkupParser.Parse("<jArgent City>"),
            Is.EqualTo(new[] { new MarkupPart(MarkupPartKind.Place, "Argent City") }));
    }

    [Test]
    public void A_link_tag_with_coordinates_that_are_not_numbers_is_place_text()
    {
        Assert.That(MarkupParser.Parse("<jArgent City(east, west)>"),
            Is.EqualTo(new[] { new MarkupPart(MarkupPartKind.Place, "Argent City(east, west)") }));
    }

    [Test]
    public void A_tag_that_is_not_closed_shows_its_text_as_plain()
    {
        var parts = MarkupParser.Parse("Collect 3 <yBottles> and talk to <bLittle Mo> at <j(1237, 613).");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("Collect 3 "),
            new MarkupPart(MarkupPartKind.Item, "Bottles"),
            Plain(" and talk to "),
            new MarkupPart(MarkupPartKind.Npc, "Little Mo"),
            Plain(" at (1237, 613).")
        }));
    }

    [Test]
    public void A_tag_that_a_new_tag_interrupts_shows_its_text_as_plain()
    {
        Assert.That(MarkupParser.Parse("<bAnne <rWolves>"), Is.EqualTo(new[]
        {
            Plain("Anne "),
            new MarkupPart(MarkupPartKind.Target, "Wolves")
        }));
    }

    [Test]
    public void A_doubled_link_tag_shows_one_link_and_drops_the_extra_end()
    {
        var parts = MarkupParser.Parse("seek out <bMarcusa> at <j<j(2065, 2732)>>. Another person");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("seek out "),
            new MarkupPart(MarkupPartKind.Npc, "Marcusa"),
            Plain(" at "),
            new MarkupPart(MarkupPartKind.Link, "(2065, 2732)", new Vector2(2065f, 2732f)),
            Plain(". Another person")
        }));
    }

    [Test]
    public void An_unknown_tag_letter_shows_as_plain_text()
    {
        Assert.That(MarkupParser.Parse("Press <x> to win"), Is.EqualTo(new[] { Plain("Press <x> to win") }));
    }

    [Test]
    public void A_less_than_sign_at_the_end_shows_as_plain_text()
    {
        Assert.That(MarkupParser.Parse("1 < 2 <"), Is.EqualTo(new[] { Plain("1 < 2 <") }));
    }

    [Test]
    public void An_empty_colour_tag_has_no_part()
    {
        Assert.That(MarkupParser.Parse("a<b>b"), Is.EqualTo(new[] { Plain("ab") }));
    }

    private static MarkupPart Plain(string text)
    {
        return new MarkupPart(MarkupPartKind.Plain, text);
    }
}
