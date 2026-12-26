using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps.Views;

public record MapSpawnArea(Rect2 Area, IReadOnlyList<MapMonster> Monsters)
{
    public static IReadOnlyList<MapSpawnArea> List(SpawnAreaTable spawnAreas, CharacterTable characters,
        string mapName)
    {
        return spawnAreas
            .Where(spawnArea => spawnArea.MapName == mapName)
            .Select(spawnArea => new MapSpawnArea(
                new Rect2(spawnArea.Start.X, spawnArea.Start.Y, spawnArea.End.X - spawnArea.Start.X,
                    spawnArea.End.Y - spawnArea.Start.Y),
                spawnArea.MonsterIds
                    .Select(id => characters.TryGetById(id, out var monster) ? monster : null)
                    .OfType<CharacterEntry>()
                    .Select(monster => new MapMonster(monster.Name, monster.Level))
                    .ToList()))
            .Where(spawnArea => spawnArea.Monsters.Count > 0)
            .ToList();
    }
}
