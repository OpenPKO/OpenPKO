using NUnit.Framework;
using OpenPKO.Client.Features.Maps;

namespace OpenPKO.Client.Tests.Features.Maps;

public class MapSpaceTests
{
    [TestCase(0f)]
    [TestCase(20f)]
    [TestCase(90f)]
    [TestCase(180f)]
    [TestCase(270f)]
    [TestCase(359f)]
    public void A_map_yaw_turned_into_a_world_yaw_and_back_is_the_same_map_yaw(float mapYaw)
    {
        Assert.That(MapSpace.ToMapYaw(MapSpace.ToWorldYaw(mapYaw)), Is.EqualTo(mapYaw).Within(0.001f));
    }
}
