using Top.Client.Features.Maps;
using Top.Client.Messages.Play.Data;
using Top.Contracts.Assets.Maps;
using Top.Contracts.Tables.Characters;

namespace Top.Client.Features.Characters.Movement;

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
