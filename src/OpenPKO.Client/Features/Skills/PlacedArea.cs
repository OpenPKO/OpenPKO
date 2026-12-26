using Godot;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Features.Skills;

public readonly record struct PlacedArea(CastArea Area, Vector2 Origin, Vector2 Direction)
{
    public static PlacedArea Place(CastArea area, Vector2 caster, Vector2 pointer)
    {
        if (area.Shape is not (AreaShape.Line or AreaShape.Fan))
        {
            return new PlacedArea(area, pointer, Vector2.Right);
        }

        var aim = pointer - caster;

        return new PlacedArea(area, caster, aim.IsZeroApprox() ? Vector2.Right : aim.Normalized());
    }

    public static Rect2 MeasureBounds(CastArea area)
    {
        return area.Shape switch
        {
            AreaShape.Line => new Rect2(0f, -area.Width, area.Length, area.Width * 2f),
            AreaShape.Square => new Rect2(-area.HalfSide, -area.HalfSide, area.HalfSide * 2f, area.HalfSide * 2f),
            AreaShape.Circle or AreaShape.Fan => new Rect2(-area.Radius, -area.Radius, area.Radius * 2f,
                area.Radius * 2f),
            _ => new Rect2()
        };
    }

    public bool Contains(Vector2 point)
    {
        return MeasureEdgeDistance(point) <= 0f;
    }

    public float MeasureEdgeDistance(Vector2 point)
    {
        var offset = point - Origin;
        var forward = offset.Dot(Direction);
        var side = offset.Dot(Direction.Orthogonal());

        return Area.Shape switch
        {
            AreaShape.Circle => offset.Length() - Area.Radius,
            AreaShape.Square => Mathf.Max(Mathf.Abs(offset.X), Mathf.Abs(offset.Y)) - Area.HalfSide,
            AreaShape.Line => Mathf.Max(Mathf.Abs(forward - (Area.Length * 0.5f)) - (Area.Length * 0.5f),
                Mathf.Abs(side) - Area.Width),
            AreaShape.Fan => Mathf.Max(offset.Length() - Area.Radius, MeasureFanSideDistance(offset, forward, side)),
            _ => float.PositiveInfinity
        };
    }

    private float MeasureFanSideDistance(Vector2 offset, float forward, float side)
    {
        var angleOffAim = Mathf.Abs(Mathf.Atan2(side, forward));
        var halfAngle = Mathf.DegToRad(Area.Angle) * 0.5f;

        return offset.Length() * Mathf.Sin(Mathf.Clamp(angleOffAim - halfAngle, -Mathf.Pi * 0.5f, Mathf.Pi * 0.5f));
    }
}
