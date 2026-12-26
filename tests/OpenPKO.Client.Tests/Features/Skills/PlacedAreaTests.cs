using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Tests.Features.Skills;

public class PlacedAreaTests
{
    private static readonly Vector2 Caster = new Vector2(100f, 200f);

    [TestCase(3.9f, 0f, true)]
    [TestCase(2.8f, 2.8f, true)]
    [TestCase(4.1f, 0f, false)]
    [TestCase(3f, -3f, false)]
    public void A_circle_has_its_centre_at_the_pointer(float dx, float dy, bool isInside)
    {
        var pointer = Caster + new Vector2(6f, 0f);
        var area = PlacedArea.Place(new CastArea(AreaShape.Circle) { Radius = 4f }, Caster, pointer);

        Assert.That(area.Contains(pointer + new Vector2(dx, dy)), Is.EqualTo(isInside));
    }

    [TestCase(2.9f, 2.9f, true)]
    [TestCase(-2.9f, 2.9f, true)]
    [TestCase(3.1f, 0f, false)]
    [TestCase(0f, -3.1f, false)]
    public void A_square_has_its_centre_at_the_pointer_and_its_sides_on_the_world_axes(float dx, float dy,
        bool isInside)
    {
        var pointer = Caster + new Vector2(5f, 5f);
        var area = PlacedArea.Place(new CastArea(AreaShape.Square) { HalfSide = 3f }, Caster, pointer);

        Assert.That(area.Contains(pointer + new Vector2(dx, dy)), Is.EqualTo(isInside));
    }

    [TestCase(0.5f, 0f, true)]
    [TestCase(7.9f, 1.4f, true)]
    [TestCase(7.9f, -1.4f, true)]
    [TestCase(8.1f, 0f, false)]
    [TestCase(4f, 1.6f, false)]
    [TestCase(-0.5f, 0f, false)]
    public void A_line_starts_at_the_character_and_turns_to_the_pointer(float forward, float side, bool isInside)
    {
        var direction = new Vector2(0f, 1f);
        var area = PlacedArea.Place(new CastArea(AreaShape.Line) { Length = 8f, Width = 1.5f }, Caster,
            Caster + (direction * 20f));
        var point = Caster + (direction * forward) + (new Vector2(1f, 0f) * side);

        Assert.That(area.Contains(point), Is.EqualTo(isInside));
    }

    [TestCase(5.9f, 0f, true)]
    [TestCase(6.1f, 0f, false)]
    [TestCase(4f, 45f, true)]
    [TestCase(4f, -45f, true)]
    [TestCase(4f, 55f, false)]
    [TestCase(4f, 180f, false)]
    public void A_fan_starts_at_the_character_and_turns_to_the_pointer(float distance, float degreesOffAim,
        bool isInside)
    {
        var aim = new Vector2(-1f, 0f);
        var area = PlacedArea.Place(new CastArea(AreaShape.Fan) { Radius = 6f, Angle = 100f }, Caster,
            Caster + (aim * 3f));
        var point = Caster + (aim.Rotated(Mathf.DegToRad(degreesOffAim)) * distance);

        Assert.That(area.Contains(point), Is.EqualTo(isInside));
    }

    [Test]
    public void A_full_fan_holds_each_direction_in_its_radius()
    {
        var area = PlacedArea.Place(new CastArea(AreaShape.Fan) { Radius = 6f, Angle = 360f }, Caster,
            Caster + new Vector2(1f, 0f));

        Assert.That(area.Contains(Caster + new Vector2(-5.9f, 0f)), Is.True);
        Assert.That(area.Contains(Caster + new Vector2(0f, 5.9f)), Is.True);
    }

    [Test]
    public void A_line_on_the_character_position_points_on_the_world_x_axis()
    {
        var area = PlacedArea.Place(new CastArea(AreaShape.Line) { Length = 8f, Width = 1f }, Caster, Caster);

        Assert.That(area.Contains(Caster + new Vector2(7f, 0f)), Is.True);
        Assert.That(area.Contains(Caster + new Vector2(0f, 7f)), Is.False);
    }

    [Test]
    public void No_area_holds_no_point()
    {
        var area = PlacedArea.Place(CastArea.None, Caster, Caster);

        Assert.That(area.Contains(Caster), Is.False);
    }
}
