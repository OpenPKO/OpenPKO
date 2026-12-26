using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Client.Features.Characters.Movement;

public class Walkability(MapGrid mapGrid, CharacterControlType controlType, MovementTerrain movementTerrain)
{
    public bool IsWalkable(int cellX, int cellY)
    {
        return mapGrid.IsWalkable(cellX, cellY, movementTerrain)
               && (!IsMonster(controlType)
                   || !mapGrid.IsSafeAreaAt(cellX / MapTile.CellsPerTile, cellY / MapTile.CellsPerTile));
    }

    private static bool IsMonster(CharacterControlType controlType)
    {
        return controlType is CharacterControlType.Monster or CharacterControlType.MonsterTree
            or CharacterControlType.MonsterMine or CharacterControlType.MonsterFish
            or CharacterControlType.MonsterDeadShip or CharacterControlType.MonsterRepairable;
    }
}
