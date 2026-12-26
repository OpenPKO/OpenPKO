using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.NpcDialogs;

namespace OpenPKO.Client.Tests.Features.NpcDialogs;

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
    public void Each_color_tag_marks_its_text_with_its_kind()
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
            Is.EqualTo(new[] { Link("Dream Island(296,494)", 296f, 494f, "Dream Island") }));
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
    public void A_tag_that_is_not_closed_keeps_its_kind_to_the_end_of_the_text()
    {
        var parts = MarkupParser.Parse("Collect 3 <yBottles> and talk to <bLittle Mo> at <j(1237, 613).");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("Collect 3 "),
            new MarkupPart(MarkupPartKind.Item, "Bottles"),
            Plain(" and talk to "),
            new MarkupPart(MarkupPartKind.Npc, "Little Mo"),
            Plain(" at "),
            Link("(1237, 613)", 1237f, 613f),
            new MarkupPart(MarkupPartKind.Place, ".")
        }));
    }

    [Test]
    public void A_tag_that_a_new_tag_interrupts_keeps_its_kind()
    {
        Assert.That(MarkupParser.Parse("<bAnne <rWolves>"), Is.EqualTo(new[]
        {
            new MarkupPart(MarkupPartKind.Npc, "Anne "),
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
            Link("(2065, 2732)", 2065f, 2732f),
            Plain(". Another person")
        }));
    }

    [Test]
    public void An_unknown_tag_letter_drops_only_the_less_than_sign_and_the_end()
    {
        var parts = MarkupParser.Parse(
            "Please help me kill 10 <Big Scorpions>! You can easily see them at <j(1184, 3557)> but beware");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("Please help me kill 10 Big Scorpions! You can easily see them at "),
            Link("(1184, 3557)", 1184f, 3557f),
            Plain(" but beware")
        }));
    }

    [Test]
    public void An_unknown_tag_letter_in_a_tag_keeps_the_kind_of_the_tag()
    {
        var parts = MarkupParser.Parse("the magical fruit is part of <bPirate King <Roland>'s treasures. Eating");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("the magical fruit is part of "),
            new MarkupPart(MarkupPartKind.Npc, "Pirate King Roland"),
            Plain("'s treasures. Eating")
        }));
    }

    [Test]
    public void A_new_line_or_indent_tag_with_no_end_still_breaks_the_line_or_indents()
    {
        var parts = MarkupParser.Parse("observe this strange occurence!<n><ts>orry to bother<nAnd then");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("observe this strange occurence!"),
            new MarkupPart(MarkupPartKind.NewLine),
            new MarkupPart(MarkupPartKind.Indent),
            Plain("sorry to bother"),
            new MarkupPart(MarkupPartKind.NewLine),
            Plain("And then")
        }));
    }

    [Test]
    public void A_less_than_sign_with_no_tag_letter_is_dropped()
    {
        Assert.That(MarkupParser.Parse("1 < 2 <"), Is.EqualTo(new[] { Plain("1  2 ") }));
    }

    [Test]
    public void A_link_with_full_width_parentheses_is_a_link()
    {
        var parts = MarkupParser.Parse(
            "<t>Go to <pDeep Blue Archipelago's Salva Haven> at <j（194, 1718）> for a journey. Talk to <bHarbor Operator Gregory>.");

        Assert.That(parts, Is.EqualTo(new[]
        {
            new MarkupPart(MarkupPartKind.Indent),
            Plain("Go to "),
            new MarkupPart(MarkupPartKind.Place, "Deep Blue Archipelago's Salva Haven"),
            Plain(" at "),
            Link("（194, 1718）", 194f, 1718f),
            Plain(" for a journey. Talk to "),
            new MarkupPart(MarkupPartKind.Npc, "Harbor Operator Gregory"),
            Plain(".")
        }));
    }

    [Test]
    public void Coordinates_at_the_end_of_another_tag_are_a_link_with_the_place_before_them()
    {
        Assert.That(MarkupParser.Parse(
                "Bring the <yOmni-Antidote> to <bHarbor Operator Fardell> at <y(3153, 674)> in exchange for 100,000G."),
            Is.EqualTo(new[]
            {
                Plain("Bring the "),
                new MarkupPart(MarkupPartKind.Item, "Omni-Antidote"),
                Plain(" to "),
                new MarkupPart(MarkupPartKind.Npc, "Harbor Operator Fardell"),
                Plain(" at "),
                Link("(3153, 674)", 3153f, 674f),
                Plain(" in exchange for 100,000G.")
            }));
        Assert.That(MarkupParser.Parse("Go to <pAscaron (1497, 1707)> and investigate if there is anything there"),
            Is.EqualTo(new[]
            {
                Plain("Go to "),
                Link("Ascaron (1497, 1707)", 1497f, 1707f, "Ascaron"),
                Plain(" and investigate if there is anything there")
            }));
        Assert.That(MarkupParser.Parse(
                "<t>I guess the Sacred Flame must have been robbed by the<r Sand Bandit (1065,3137)>, who are outside"),
            Is.EqualTo(new[]
            {
                new MarkupPart(MarkupPartKind.Indent),
                Plain("I guess the Sacred Flame must have been robbed by the"),
                Link(" Sand Bandit (1065,3137)", 1065f, 3137f, "Sand Bandit"),
                Plain(", who are outside")
            }));
    }

    [Test]
    public void Coordinates_in_the_middle_of_a_tag_are_a_link_between_two_parts_of_the_tag()
    {
        var parts = MarkupParser.Parse(
            "Test your knowledge now, Talk to <b Jack Arrow (230, 579) at Skeletar Isle within 7 minutes>.");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("Test your knowledge now, Talk to "),
            new MarkupPart(MarkupPartKind.Npc, " Jack Arrow "),
            Link("(230, 579)", 230f, 579f),
            new MarkupPart(MarkupPartKind.Npc, " at Skeletar Isle within 7 minutes"),
            Plain(".")
        }));
    }

    [Test]
    public void Coordinates_out_of_a_tag_are_a_link()
    {
        Assert.That(MarkupParser.Parse("Look for Merrix at (1118, 3611)"),
            Is.EqualTo(new[] { Plain("Look for Merrix at "), Link("(1118, 3611)", 1118f, 3611f) }));
        Assert.That(MarkupParser.Parse("Ask the Prison Guard at (316,208) how to leave the jail."),
            Is.EqualTo(new[]
            {
                Plain("Ask the Prison Guard at "), Link("(316,208)", 316f, 208f), Plain(" how to leave the jail.")
            }));
        Assert.That(MarkupParser.Parse("找奈奈(798,369)聊聊"),
            Is.EqualTo(new[] { Plain("找奈奈"), Link("(798,369)", 798f, 369f), Plain("聊聊") }));
        Assert.That(MarkupParser.Parse(
                "Look for <rNewbie Guide - Senna> at (2223, 2785) to understand more about <rClasses> and <rAttributes>"),
            Is.EqualTo(new[]
            {
                Plain("Look for "),
                new MarkupPart(MarkupPartKind.Target, "Newbie Guide - Senna"),
                Plain(" at "),
                Link("(2223, 2785)", 2223f, 2785f),
                Plain(" to understand more about "),
                new MarkupPart(MarkupPartKind.Target, "Classes"),
                Plain(" and "),
                new MarkupPart(MarkupPartKind.Target, "Attributes")
            }));
    }

    [Test]
    public void Coordinates_before_a_stray_end_are_a_link_and_the_end_is_dropped()
    {
        var parts = MarkupParser.Parse(
            "Kill 30 <yNavy Riflemen> and return to <bIcicle Royal - Mas> at (1346, 451)>.");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("Kill 30 "),
            new MarkupPart(MarkupPartKind.Item, "Navy Riflemen"),
            Plain(" and return to "),
            new MarkupPart(MarkupPartKind.Npc, "Icicle Royal - Mas"),
            Plain(" at "),
            Link("(1346, 451)", 1346f, 451f),
            Plain(".")
        }));
    }

    [Test]
    public void A_place_name_in_the_parentheses_is_the_place_of_the_link()
    {
        Assert.That(MarkupParser.Parse(
                "Snowy White Plume is dropped by White Owlie (Ascaron 1360, 2683), and Black Feather is dropped by Owlie (Ascaron 1461, 3018)."),
            Is.EqualTo(new[]
            {
                Plain("Snowy White Plume is dropped by White Owlie "),
                Link("(Ascaron 1360, 2683)", 1360f, 2683f, "Ascaron"),
                Plain(", and Black Feather is dropped by Owlie "),
                Link("(Ascaron 1461, 3018)", 1461f, 3018f, "Ascaron"),
                Plain(".")
            }));
        Assert.That(MarkupParser.Parse("this is the location of Terra Gold Ore (Magical Ocean 1381,3134), here you are"),
            Is.EqualTo(new[]
            {
                Plain("this is the location of Terra Gold Ore "),
                Link("(Magical Ocean 1381,3134)", 1381f, 3134f, "Magical Ocean"),
                Plain(", here you are")
            }));
    }

    [Test]
    public void A_place_name_in_another_language_in_the_parentheses_is_the_place_of_the_link()
    {
        var parts = MarkupParser.Parse("<t>我虽精通烹饪，但原材料还需你的帮助。铁甲蟹(加纳1773,2517)身上1份<y蟹壳>是美味高汤的低料");

        Assert.That(parts, Is.EqualTo(new[]
        {
            new MarkupPart(MarkupPartKind.Indent),
            Plain("我虽精通烹饪，但原材料还需你的帮助。铁甲蟹"),
            Link("(加纳1773,2517)", 1773f, 2517f, "加纳"),
            Plain("身上1份"),
            new MarkupPart(MarkupPartKind.Item, "蟹壳"),
            Plain("是美味高汤的低料")
        }));
    }

    [Test]
    public void Coordinates_with_text_after_the_parenthesis_in_a_tag_are_a_link_in_the_tag()
    {
        var parts = MarkupParser.Parse("Seems like some kind of handwriting, <p'(1843, 1717)'>. It must be");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("Seems like some kind of handwriting, "),
            new MarkupPart(MarkupPartKind.Place, "'"),
            Link("(1843, 1717)", 1843f, 1717f),
            new MarkupPart(MarkupPartKind.Place, "'"),
            Plain(". It must be")
        }));
    }

    [Test]
    public void Each_coordinate_pair_of_a_list_is_a_link_also_with_a_space_at_the_end_of_the_text()
    {
        var parts = MarkupParser.Parse(
            "mainland in Ascaron (2110,2677), Zilongjin sea in the Magicsea (1126, 3416), blink in the Caribbean (619, 965) ");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("mainland in Ascaron "),
            Link("(2110,2677)", 2110f, 2677f),
            Plain(", Zilongjin sea in the Magicsea "),
            Link("(1126, 3416)", 1126f, 3416f),
            Plain(", blink in the Caribbean "),
            Link("(619, 965)", 619f, 965f),
            Plain(" ")
        }));
    }

    [Test]
    public void Coordinates_in_an_npc_talk_text_are_a_link()
    {
        var parts = MarkupParser.Parse(
            "To check the coordinates of monsters in game, all you have to do is look for a Drunkyard in Argent City Bar at (2222, 288). He can tell you the coordinates for a fee.");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Plain("To check the coordinates of monsters in game, all you have to do is look for a Drunkyard in Argent City Bar at "),
            Link("(2222, 288)", 2222f, 288f),
            Plain(". He can tell you the coordinates for a fee.")
        }));
    }

    [Test]
    public void Coordinates_with_no_parentheses_are_plain_text()
    {
        Assert.That(MarkupParser.Parse("Go search the Merman Prince - Hassan at 1254,3491."),
            Is.EqualTo(new[] { Plain("Go search the Merman Prince - Hassan at 1254,3491.") }));
    }

    [Test]
    public void Coordinates_in_a_tag_with_an_unknown_letter_are_a_link()
    {
        var parts = MarkupParser.Parse("<t><bMinelli> is in <pMagical Ocean> at <(1244, 3186)>.");

        Assert.That(parts, Is.EqualTo(new[]
        {
            new MarkupPart(MarkupPartKind.Indent),
            new MarkupPart(MarkupPartKind.Npc, "Minelli"),
            Plain(" is in "),
            new MarkupPart(MarkupPartKind.Place, "Magical Ocean"),
            Plain(" at "),
            Link("(1244, 3186)", 1244f, 3186f),
            Plain(".")
        }));
    }

    [Test]
    public void Links_with_a_place_name_follow_each_other_with_a_tag_of_an_unknown_letter_between_them()
    {
        var parts = MarkupParser.Parse("<jIcicle(1403,632)>< bYeti>, <jRegion of Demon(587,112)> <bMutated White Bobcat>");

        Assert.That(parts, Is.EqualTo(new[]
        {
            Link("Icicle(1403,632)", 1403f, 632f, "Icicle"),
            Plain(" bYeti, "),
            Link("Region of Demon(587,112)", 587f, 112f, "Region of Demon"),
            Plain(" "),
            new MarkupPart(MarkupPartKind.Npc, "Mutated White Bobcat")
        }));
    }

    [Test]
    public void Coordinates_above_4096_are_not_a_link()
    {
        Assert.That(MarkupParser.Parse("<j(4097, 10)> or (10, 5000)"), Is.EqualTo(new[]
        {
            new MarkupPart(MarkupPartKind.Place, "(4097, 10)"),
            Plain(" or (10, 5000)")
        }));
    }

    [Test]
    public void An_empty_color_tag_has_no_part()
    {
        Assert.That(MarkupParser.Parse("a<b>b"), Is.EqualTo(new[] { Plain("ab") }));
    }

    private static MarkupPart Plain(string text)
    {
        return new MarkupPart(MarkupPartKind.Plain, text);
    }

    private static MarkupPart Link(string text, float x, float y, string place = "")
    {
        return new MarkupPart(MarkupPartKind.Link, text, new Vector2(x, y), place);
    }
}
