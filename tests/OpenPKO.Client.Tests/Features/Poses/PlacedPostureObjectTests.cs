using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Poses;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.Poses;

public class PlacedPostureObjectTests
{
    private const float Tolerance = 0.001f;

    [Test]
    public void A_bench_turned_by_its_placement_gives_the_anchor_angle_and_height_of_the_original_click()
    {
        var bench = Place(new PostureEntry { Posture = PostureKind.Sit, Anchor = new Float3(0f, 0.65f, 0.2f), Yaw = 90f },
            new MapPlacement { X = 4f, Y = 8f, Yaw = 90f }, height: 2f);

        var posture = bench.ToPosture();

        Assert.That(posture.Action, Is.EqualTo(30));
        Assert.That(posture.Angle, Is.EqualTo(90));
        Assert.That(posture.Position.X, Is.EqualTo(4.65f).Within(Tolerance));
        Assert.That(posture.Position.Y, Is.EqualTo(8f).Within(Tolerance));
        Assert.That(posture.Height, Is.EqualTo(2.2f).Within(Tolerance));
    }

    [Test]
    public void A_wall_with_no_placement_turn_gives_the_lean_action_and_the_angle_of_its_half_turn()
    {
        var wall = Place(new PostureEntry { Posture = PostureKind.Lean, Anchor = new Float3(0f, 0.5f, 0f), Yaw = 0f },
            new MapPlacement { X = 4f, Y = 8f, Yaw = 0f }, height: 1f);

        var posture = wall.ToPosture();

        Assert.That(posture.Action, Is.EqualTo(31));
        Assert.That(posture.Angle, Is.EqualTo(270));
        Assert.That(posture.Position.X, Is.EqualTo(4f).Within(Tolerance));
        Assert.That(posture.Position.Y, Is.EqualTo(7.5f).Within(Tolerance));
    }

    [TestCase(10.7f, 180f, 100)]
    [TestCase(30.7f, 0f, -59)]
    public void The_object_angle_drops_its_fraction_before_it_adds_90_and_can_be_negative(float yaw,
        float placementYaw, int expected)
    {
        var bench = Place(new PostureEntry { Posture = PostureKind.Sit, Yaw = yaw },
            new MapPlacement { X = 4f, Y = 8f, Yaw = placementYaw }, height: 2f);

        Assert.That(bench.ToPosture().Angle, Is.EqualTo(expected));
    }

    private static PlacedPostureObject Place(PostureEntry entry, MapPlacement placement, float height)
    {
        var transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(180f - placement.Yaw)),
            new Vector3(placement.X, height, placement.Y));

        return new PlacedPostureObject(entry, placement, transform, new Aabb());
    }
}
