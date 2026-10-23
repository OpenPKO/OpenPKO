using Godot;
using Top.Client.Features.World;

namespace Top.Client.Features.Characters;

public class CharacterPicker(CharacterRegistry characterRegistry, uint mainCharacterId, float reach = 200f,
    float minimumRadius = 0.4f)
{
    public Character? Pick(Camera3D camera, Vector2 onViewport)
    {
        return BoundsPicker.PickNearest(camera, onViewport, reach, characterRegistry.Characters, MeasureBounds);
    }

    private Aabb? MeasureBounds(Character character)
    {
        if (character.State.WorldId == mainCharacterId || !character.IsBodyShown || !character.IsInsideTree())
        {
            return null;
        }

        var radius = Mathf.Max(character.Entry.Size.Radius, minimumRadius);
        var foot = character.GlobalPosition;

        return new Aabb(new Vector3(foot.X - radius, foot.Y, foot.Z - radius),
            new Vector3(radius * 2f, character.Entry.Size.Height, radius * 2f));
    }
}
