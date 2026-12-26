using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.NpcDialogs;

public class LinkPlaceLookupTests
{
    private const string Ascaron = "Ascaron";

    private const string MagicalOcean = "Magical Ocean";

    private static readonly LinkPlaceLookup NearNpcPlaces = new(
        new MapTable([
            new MapEntry { Id = 1, Name = "garner", DisplayName = Ascaron },
            new MapEntry { Id = 2, Name = "magicsea", DisplayName = MagicalOcean },
            new MapEntry { Id = 3, Name = "darkblue", DisplayName = "Deep Blue" }
        ]),
        new NpcTable([
            new NpcEntry { Id = 1, Name = "Argent Secretary - Salvier", MapName = Ascaron, Position = new Float2(2219f, 2749f) },
            new NpcEntry { Id = 2, Name = "Shaitan Teleporter - May", MapName = MagicalOcean, Position = new Float2(917f, 3582f) },
            new NpcEntry { Id = 3, Name = "Harbor Operator - Gregory", MapName = "Deep Blue", Position = new Float2(1500f, 1500f) },
            new NpcEntry { Id = 4, Name = "Pirate Decky", MapName = MagicalOcean, Position = new Float2(1505f, 1500f) }
        ]),
        new AreaTable([]));

    private static readonly LinkPlaceLookup Places = new(
        new MapTable([
            new MapEntry { Id = 1, Name = "garner", DisplayName = "Ascaron" },
            new MapEntry { Id = 2, Name = "magicsea", DisplayName = "Magical Ocean" }
        ]),
        new NpcTable([
            new NpcEntry { Id = 1, Name = "Senna", MapName = "Ascaron" },
            new NpcEntry { Id = 2, Name = "Granny Dong", MapName = "Magical Ocean" }
        ]),
        new AreaTable([]));

    [Test]
    public void A_quest_place_link_on_the_current_map_gives_a_point_and_a_link_to_another_map_gives_none()
    {
        LoggedQuest[] quests =
        [
            Quest(1, "Go to <jAscaron(1497, 1707)>, then to <jMagical Ocean(1350, 550)>."),
            new LoggedQuest(2, QuestLogState.InProgress),
            Quest(3, "See <jSenna(2223, 2785)> and <jGranny Dong(795,363)>. Talk to <bSenna>.")
        ];

        Assert.That(Places.ListQuestPoints(quests, Ascaron, _ => 0),
            Is.EqualTo(new[] { new Vector2(1497f, 1707f), new Vector2(2223f, 2785f) }));
    }

    [Test]
    public void A_place_link_in_a_text_objective_gives_a_point_once()
    {
        LoggedQuest[] quests =
        [
            Quest(1, "See <jSenna(2223, 2785)>.",
                new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Look for <jSenna(2223, 2785)>"),
                new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Buy wine at <jArgent Bar(2222, 2989)>"))
        ];

        Assert.That(Places.ListQuestPoints(quests, Ascaron, _ => 0),
            Is.EqualTo(new[] { new Vector2(2223f, 2785f), new Vector2(2222f, 2989f) }));
    }

    [TestCase("Look for Salvier at (2219, 2748)", Ascaron, true)]
    [TestCase("Look for Salvier at (2219, 2748)", MagicalOcean, false)]
    [TestCase("Little Fish is in Shaitan City at <j(917, 3572)>", Ascaron, false)]
    [TestCase("Little Fish is in Shaitan City at <j(917, 3572)>", MagicalOcean, true)]
    public void A_coordinate_with_no_place_takes_the_map_of_the_npcs_next_to_it(string text, string mapName,
        bool isOnMap)
    {
        Assert.That(NearNpcPlaces.IsOnMap(LinkOf(text), mapName, _ => 0), Is.EqualTo(isOnMap));
    }

    [TestCase(Ascaron)]
    [TestCase(MagicalOcean)]
    public void A_coordinate_with_no_place_and_no_npc_next_to_it_is_on_the_current_map(string mapName)
    {
        Assert.That(NearNpcPlaces.IsOnMap(LinkOf("Hunt at (100, 100)"), mapName, _ => 0), Is.True);
    }

    [Test]
    public void A_coordinate_next_to_npcs_of_two_maps_is_on_the_current_map()
    {
        Assert.That(NearNpcPlaces.IsOnMap(LinkOf("Meet at (1502, 1500)"), Ascaron, _ => 0), Is.True);
    }

    [Test]
    public void A_place_that_no_table_knows_takes_the_map_of_the_npcs_next_to_its_coordinate()
    {
        Assert.That(NearNpcPlaces.IsOnMap(LinkOf("Find the <jRelay Officer(915, 3580)>"), Ascaron, _ => 0),
            Is.False);
    }

    [TestCase("(2219, 2761)", false)]
    [TestCase("(2219, 2762)", true)]
    public void An_npc_is_next_to_a_coordinate_up_to_12_units_away(string coordinate, bool isOnMap)
    {
        Assert.That(NearNpcPlaces.IsOnMap(LinkOf("Go to " + coordinate), MagicalOcean, _ => 0),
            Is.EqualTo(isOnMap));
    }

    [Test]
    public void A_quest_point_next_to_an_npc_on_another_map_is_left_out()
    {
        LoggedQuest[] quests = [Quest(1, "See Salvier at (2219, 2748), then Little Fish at (917, 3572).")];

        Assert.That(NearNpcPlaces.ListQuestPoints(quests, Ascaron, _ => 0),
            Is.EqualTo(new[] { new Vector2(2219f, 2748f) }));
    }

    private static MarkupPart LinkOf(string text)
    {
        return MarkupParser.Parse(text).Single(LinkPlaceLookup.IsPlaceLink);
    }

    private static LoggedQuest Quest(int questId, string text, params QuestObjective[] objectives)
    {
        return new LoggedQuest(questId, QuestLogState.InProgress, "Quest",
            new QuestDetails(objectives, QuestRewardMode.All, [], text));
    }
}
