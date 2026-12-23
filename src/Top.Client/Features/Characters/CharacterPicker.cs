using System;
using System.Linq;
using Godot;
using Top.Client.Features.World;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Characters;

public class CharacterPicker(CharacterRegistry characterRegistry, uint mainCharacterId, float rayLength = 200f,
    float minimumRadius = 0.4f, float margin = 0.4f)
{
    public Character? Pick(PickRay ray)
    {
        return BoundsPicker.PickNearest(ray, rayLength, characterRegistry.Characters, MeasureOtherBounds,
            MeasureDanger);
    }

    public Character? PickWithMainCharacter(PickRay ray)
    {
        return BoundsPicker.PickNearest(ray, rayLength, characterRegistry.Characters, MeasureBounds, MeasureDanger);
    }

    public Character? PickTarget(PickRay ray, Func<Character, bool> isTarget)
    {
        return BoundsPicker.PickNearest(ray, rayLength, characterRegistry.Characters.Where(isTarget), MeasureBounds,
            MeasureDanger);
    }

    private static int MeasureDanger(Character character)
    {
        return character.State.ControlType switch
        {
            CharacterControlType.Player => 1,
            CharacterControlType.Npc => 2,
            CharacterControlType.NpcEvent or CharacterControlType.MonsterTree or CharacterControlType.MonsterMine
                or CharacterControlType.MonsterFish or CharacterControlType.MonsterDeadShip => 7,
            CharacterControlType.PlayerPet => 8,
            CharacterControlType.MonsterRepairable => 9,
            CharacterControlType.Monster => 10,
            _ => 0
        };
    }

    private Aabb? MeasureOtherBounds(Character character)
    {
        return character.State.WorldId == mainCharacterId ? null : MeasureBounds(character);
    }

    private Aabb? MeasureBounds(Character character)
    {
        if (!character.IsBodyShown || !character.IsInsideTree())
        {
            return null;
        }

        var radius = Mathf.Max(character.Entry.Size.Radius, minimumRadius) + margin;
        var foot = character.GlobalPosition;

        return new Aabb(new Vector3(foot.X - radius, foot.Y, foot.Z - radius),
            new Vector3(radius * 2f, character.Entry.Size.Height + margin, radius * 2f));
    }
}
