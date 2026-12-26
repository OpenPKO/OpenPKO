using System.Collections.Generic;
using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.Maps.Views;

public class MapListRowTests
{
    [Test]
    public void The_list_holds_the_npcs_of_the_current_map_in_name_order_with_the_role_split_from_the_name()
    {
        var rows = MapListRow.ListNpcs(
        [
            new NpcEntry { Name = "Trader - Chiroro", Position = new Float2(2331f, 2821f), MapName = "Ascaron" },
            new NpcEntry { Name = "Granny Dong", Position = new Float2(1310f, 507f), MapName = "Magical Ocean" },
            new NpcEntry { Name = "Blacksmith - Goldie", Position = new Float2(2193f, 2706f), MapName = "Ascaron" },
            new NpcEntry { Name = "Granny Beldi", Position = new Float2(2277f, 2769f), MapName = "Ascaron" },
        ], "Ascaron");

        Assert.That(rows, Is.EqualTo(new[]
        {
            new MapListRow("Chiroro", "Trader", 0, new Vector2(2331f, 2821f)),
            new MapListRow("Goldie", "Blacksmith", 0, new Vector2(2193f, 2706f)),
            new MapListRow("Granny Beldi", string.Empty, 0, new Vector2(2277f, 2769f)),
        }));
    }

    [Test]
    public void The_list_holds_the_monsters_of_the_current_map_in_level_order()
    {
        var rows = MapListRow.ListMonsters(
        [
            new MonsterListEntry { Name = "Mini Bee", Level = 5, Position = new Float2(2077f, 2772f), MapName = "Ascaron" },
            new MonsterListEntry { Name = "Snowman", Level = 30, Position = new Float2(1300f, 500f), MapName = "Magical Ocean" },
            new MonsterListEntry { Name = "Mystic Shrub", Level = 1, Position = new Float2(2092f, 2654f), MapName = "Ascaron" },
        ], "Ascaron", new CharacterTable([]));

        Assert.That(rows, Is.EqualTo(new[]
        {
            new MapListRow("Mystic Shrub", string.Empty, 1, new Vector2(2092f, 2654f)),
            new MapListRow("Mini Bee", string.Empty, 5, new Vector2(2077f, 2772f)),
        }));
    }

    [Test]
    public void A_monster_row_carries_the_monster_with_the_same_name_and_level_or_else_the_same_name()
    {
        var characters = new CharacterTable([
            new CharacterEntry { Id = 1, Name = "Yeti", Level = 31, ControlType = ControlType.Npc },
            new CharacterEntry { Id = 2, Name = "Yeti", Level = 40, ControlType = ControlType.Monster },
            new CharacterEntry { Id = 3, Name = "Yeti", Level = 31, ControlType = ControlType.Monster },
        ]);

        var rows = MapListRow.ListMonsters(
        [
            new MonsterListEntry { Name = "Yeti", Level = 31, MapName = "Ascaron" },
            new MonsterListEntry { Name = "Yeti", Level = 50, MapName = "Ascaron" },
            new MonsterListEntry { Name = "Snowman", Level = 60, MapName = "Ascaron" },
        ], "Ascaron", characters);

        Assert.That(rows.Select(row => row.Monster?.Id), Is.EqualTo(new int?[] { 3, 2, null }));
    }

    [Test]
    public void The_search_keeps_the_rows_whose_name_or_role_has_the_text_in_any_case()
    {
        var goldie = new MapListRow("Goldie", "Blacksmith", 0, new Vector2(2193f, 2706f));
        var beldi = new MapListRow("Granny Beldi", string.Empty, 0, new Vector2(2277f, 2769f));
        var jimberry = new MapListRow("Jimberry", "Grocery", 0, new Vector2(2232f, 2729f));
        IReadOnlyList<MapListRow> rows = [goldie, beldi, jimberry];

        Assert.That(MapListRow.Filter(rows, "gR"), Is.EqualTo(new[] { beldi, jimberry }));
        Assert.That(MapListRow.Filter(rows, "smith"), Is.EqualTo(new[] { goldie }));
        Assert.That(MapListRow.Filter(rows, string.Empty), Is.EqualTo(rows));
    }
}
