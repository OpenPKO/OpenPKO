using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps.Views;

public readonly record struct MapListRow(
    string Title,
    string Detail,
    int Level,
    Vector2 Position,
    CharacterEntry? Monster = null)
{
    public static IReadOnlyList<MapListRow> ListNpcs(IEnumerable<NpcEntry> npcs, string? mapName)
    {
        return npcs
            .Where(npc => npc.MapName == mapName)
            .Select(npc => ToNpcRow(npc.Name, new Vector2(npc.Position.X, npc.Position.Y)))
            .OrderBy(row => row.Title, StringComparer.InvariantCultureIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<MapListRow> ListMonsters(IEnumerable<MonsterListEntry> monsters, string? mapName,
        CharacterTable characters)
    {
        return monsters
            .Where(monster => monster.MapName == mapName)
            .Select(monster => new MapListRow(monster.Name, string.Empty, monster.Level,
                new Vector2(monster.Position.X, monster.Position.Y),
                FindMonster(characters, monster.Name, monster.Level)))
            .OrderBy(row => row.Level)
            .ToList();
    }

    public static IReadOnlyList<MapListRow> Filter(IReadOnlyList<MapListRow> rows, string query)
    {
        return rows
            .Where(row => row.Title.Contains(query, StringComparison.InvariantCultureIgnoreCase)
                          || row.Detail.Contains(query, StringComparison.InvariantCultureIgnoreCase))
            .ToList();
    }

    private static CharacterEntry? FindMonster(CharacterTable characters, string name, int level)
    {
        var monsters = characters
            .Where(character => character.ControlType == ControlType.Monster && character.Name == name)
            .ToList();

        return monsters.FirstOrDefault(monster => monster.Level == level) ?? monsters.FirstOrDefault();
    }

    private static MapListRow ToNpcRow(string fullName, Vector2 position)
    {
        var name = NpcFullName.Parse(fullName);

        return new MapListRow(name.Name, name.Role, 0, position);
    }
}
