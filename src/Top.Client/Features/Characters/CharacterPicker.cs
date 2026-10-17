using Godot;

namespace Top.Client.Features.Characters;

public class CharacterPicker(CharacterRegistry characterRegistry, uint playerId, float reach = 200f,
    float minimumRadius = 0.4f)
{
    public Character? Pick(Camera3D camera, Vector2 onViewport)
    {
        var origin = camera.ProjectRayOrigin(onViewport);
        var end = origin + (camera.ProjectRayNormal(onViewport) * reach);
        Character? nearest = null;
        var nearestDistance = float.MaxValue;

        foreach (var character in characterRegistry.Characters)
        {
            var bounds = MeasureBounds(character);

            if (character.State.WorldId == playerId || !character.IsBodyShown
                || !bounds.IntersectsSegment(origin, end))
            {
                continue;
            }

            var distance = origin.DistanceTo(bounds.GetCenter());

            if (distance < nearestDistance)
            {
                nearest = character;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private Aabb MeasureBounds(Character character)
    {
        var radius = Mathf.Max(character.Entry.Size.Radius, minimumRadius);
        var foot = character.GlobalPosition;

        return new Aabb(new Vector3(foot.X - radius, foot.Y, foot.Z - radius),
            new Vector3(radius * 2f, character.Entry.Size.Height, radius * 2f));
    }
}
