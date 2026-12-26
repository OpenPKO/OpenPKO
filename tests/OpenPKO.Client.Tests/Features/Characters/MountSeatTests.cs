using System;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Characters
{
    public class MountSeatTests
    {
        private const int LanceTypeId = 1;

        private const int PhyllisTypeId = 3;

        private const float Tolerance = 1e-5f;

        [TestCase(1, 1)]
        [TestCase(4, 1)]
        [TestCase(2, 1)]
        [TestCase(16, 1)]
        [TestCase(30, 1)]
        [TestCase(5, 5)]
        [TestCase(6, 5)]
        public void A_rider_pose_maps_to_the_waiting_or_run_pose_of_the_mount(int riderPose, int mountAction)
        {
            Assert.That(MountSeat.SelectMountAction(riderPose), Is.EqualTo(mountAction));
        }

        [TestCase(7)]
        [TestCase(17)]
        [TestCase(39)]
        [TestCase(42)]
        public void An_attack_skill_or_death_pose_hides_the_mount(int riderPose)
        {
            Assert.That(MountSeat.SelectMountAction(riderPose), Is.Null);
        }

        [TestCase(LanceTypeId, 30, -0.1f)]
        [TestCase(PhyllisTypeId, 16, 0.2f)]
        public void The_seat_of_a_body_type_has_its_rider_action_and_height(int riderTypeId, int riderAction,
            float riderHeight)
        {
            var seat = MountSeat.Find(BabyBlackDragon(), riderTypeId)!;

            Assert.That(seat.CharacterId, Is.EqualTo(791));
            Assert.That(seat.BoneId, Is.EqualTo(3));
            Assert.That(seat.RiderActionId, Is.EqualTo(riderAction));
            Assert.That(seat.RiderHeight, Is.EqualTo(riderHeight));
        }

        [TestCase(0)]
        [TestCase(5)]
        public void A_body_type_with_no_seat_has_no_mount(int riderTypeId)
        {
            Assert.That(MountSeat.Find(BabyBlackDragon(), riderTypeId), Is.Null);
        }

        [Test]
        public void The_rider_sits_at_the_mount_bone_height_plus_the_rider_height()
        {
            var seat = MountSeat.Find(BabyBlackDragon(), PhyllisTypeId)!;

            Assert.That(seat.MeasureRideHeight(boneHeight: 1.1f), Is.EqualTo(1.3f).Within(Tolerance));
        }

        [Test]
        public void The_mount_stands_on_the_ground_under_the_rider_pelvis_moved_by_the_offset()
        {
            var seat = MountSeat.Find(BabyBlackDragon(), PhyllisTypeId)!;

            var position = seat.MeasureMountPosition(new Vector3(0.1f, 0.9f, -0.05f), rideHeight: 1.3f);

            Assert.That(position.X, Is.EqualTo(0.05f).Within(Tolerance));
            Assert.That(position.Y, Is.EqualTo(-1.3f).Within(Tolerance));
            Assert.That(position.Z, Is.EqualTo(-0.35f).Within(Tolerance));
        }

        [TestCase(0f)]
        [TestCase(37f)]
        [TestCase(90f)]
        [TestCase(200f)]
        public void The_mount_offset_turns_with_the_rider_as_in_the_legacy_client(float yaw)
        {
            var seat = MountSeat.Find(BabyBlackDragon(), PhyllisTypeId)!;
            var riderBasis = new Basis(Vector3.Up, MapSpace.ToWorldYaw(yaw));
            var angle = Mathf.DegToRad(yaw);
            var legacyX = (0.05f * MathF.Cos(angle)) - (0.3f * MathF.Sin(angle));
            var legacyY = (0.05f * MathF.Sin(angle)) + (0.3f * MathF.Cos(angle));

            var world = riderBasis * seat.MeasureMountPosition(Vector3.Zero, rideHeight: 0f);

            Assert.That(world.X, Is.EqualTo(legacyX).Within(Tolerance));
            Assert.That(world.Z, Is.EqualTo(legacyY).Within(Tolerance));
        }

        private static ItemMount BabyBlackDragon()
        {
            return new ItemMount
            {
                CharacterId = 791,
                BoneId = 3,
                RiderHeights = [-0.1f, -0.1f, 0.2f, 0.2f],
                Offset = new Float2(0.05f, 0.3f),
                RiderActionIds = [30, 30, 16, 16],
            };
        }
    }
}
