using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BeginActionRequestTests
    {
        private const string Header = "00000001" + "00000001";

        private const string MoveAction = "01";

        private const string TwoMeterWalkWest = "0010" + "A36D0300" + "33500400" + "DB6C0300" + "33500400";

        private const string PinnedMoveHex = Header + MoveAction + TwoMeterWalkWest;

        private const string ItemMoveAction = "0C";

        private const string WholeStackFromFirstToSeventhSlot = "0000" + "0014" + "0006";

        private const string ItemMoveHex = Header + ItemMoveAction + WholeStackFromFirstToSeventhSlot;

        private const string TemporaryItemDragAction = "1D";

        private const string WholeStackFromThirdTemporarySlotToEighthSlot = "0002" + "0005" + "0007";

        private const string TemporaryItemDragHex =
            Header + TemporaryItemDragAction + WholeStackFromThirdTemporarySlotToEighthSlot;

        private const string BankMoveAction = "1A";

        private const string FortyFromFifthBagSlotToThirdBankSlot = "00" + "0004" + "0028" + "01" + "0002";

        private const string BankMoveHex = Header + BankMoveAction + FortyFromFifthBagSlotToThirdBankSlot;

        private const string BankCloseHex = Header + "1B";

        private const string GuildBankRequestHex = Header + "1F";

        private const string ItemUseAction = "0B";

        private const string ItemUseHex = Header + ItemUseAction + "0005" + "FFFF";

        private const string ItemUnfixAction = "0A";

        private const string ItemUnfixToSlotHex = Header + ItemUnfixAction + "07" + "000C";

        private const string ItemUnfixToGroundHex =
            Header + ItemUnfixAction + "02" + "FFFE" + "00036DA3" + "00045033";

        private const string ItemThrowAction = "09";

        private const string ThreeFromFifthSlotAtTheDropPosition = "0004" + "0003" + "00036DA3" + "00045033";

        private const string ItemThrowHex = Header + ItemThrowAction + ThreeFromFifthSlotAtTheDropPosition;

        private const string ItemDeleteAction = "0D";

        private const string ItemDeleteHex = Header + ItemDeleteAction + "0005";

        private const string StopStateAction = "14";

        private const string StopStealthHex = Header + StopStateAction + "002B";

        private const string ShortcutAction = "19";

        private const string FightSkill475InSixthSlot = "05" + "02" + "01DB";

        private const string ShortcutHex = Header + ShortcutAction + FightSkill475InSixthSlot;

        private const string EventAction = "12";

        private const string PortalEventOfThePinnedPortal = "B00028C4" + "03000000" + "0001";

        private const string EventHex = Header + EventAction + PortalEventOfThePinnedPortal;

        private const string SkillPoseAction = "15";

        private const string LeanAction = "10";

        private const string SitOnABenchFacingEast = "0000001E" + "0000005A" + "0000044C" + "000007D0" + "0000015E";

        private const string LeanHex = Header + LeanAction + SitOnABenchFacingEast;

        private const string SeatFacingEast = "005A" + "0010";

        private const string SkillPoseHex = Header + SkillPoseAction + SeatFacingEast;

        private const string SkillAction = "02";

        private const string PinnedSkillHex = "0000000F" + "00000001" + SkillAction + "02" + "00" + "0010" +
            "61470300" + "CE0A0400" + "25450300" + "200A0400" + "00000026" + "B0002F97" + "02002E2F";

        private static readonly Point[] PinnedPath = { new Point(224675, 282675), new Point(224475, 282675) };

        private static readonly Point[] PinnedSkillPath = { new Point(214881, 264910), new Point(214309, 264736) };

        [Test]
        public void A_move_writes_the_bytes_the_reference_server_accepted()
        {
            var request = new MoveRequest(1, 1, PinnedPath);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(PinnedMoveHex)));
        }

        [Test]
        public void A_pinned_move_names_the_character_the_packet_and_the_path()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedMoveHex));

            var request = BeginActionRequest.Read(packet);

            Assert.That(request.WorldId, Is.EqualTo(1));
            Assert.That(request.PacketId, Is.EqualTo(1));
            Assert.That(request.ActionType, Is.EqualTo(MoveRequest.Action));
            Assert.That(((MoveRequest)request).Path, Is.EqualTo(PinnedPath));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_writes_the_bytes_the_reference_server_accepted()
        {
            var request = new SkillRequest(15, 1, SkillRequest.WalkThenCast, 0, PinnedSkillPath, 38, 0xB0002F97,
                0x02002E2F);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(PinnedSkillHex)));
        }

        [Test]
        public void A_pinned_skill_names_the_path_the_skill_and_the_target()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedSkillHex));

            var request = (SkillRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(SkillRequest.Action));
            Assert.That(request.MoveType, Is.EqualTo(SkillRequest.WalkThenCast));
            Assert.That(request.FightId, Is.Zero);
            Assert.That(request.Path, Is.EqualTo(PinnedSkillPath));
            Assert.That(request.SkillId, Is.EqualTo(38));
            Assert.That(request.TargetId, Is.EqualTo(0xB0002F97));
            Assert.That(request.TargetHandle, Is.EqualTo(0x02002E2F));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_on_a_ground_point_writes_x_and_y_in_the_target_fields()
        {
            var request = new SkillRequest(15, 1, SkillRequest.WalkThenCast, 0, PinnedSkillPath, 35,
                new Point(214309, 264736));

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes("0000000F" + "00000001" + SkillAction + "02" +
                "00" + "0010" + "61470300" + "CE0A0400" + "25450300" + "200A0400" + "00000023" + "00034525" +
                "00040A20")));
            Assert.That(request.TargetPoint, Is.EqualTo(new Point(214309, 264736)));
        }

        [Test]
        public void A_skill_that_casts_in_place_has_no_path()
        {
            var packet = new PacketReader(Hex.Bytes(Header + SkillAction + "01" + "00" + "0000001C" + "00000BC2" +
                "03000000"));

            var request = (SkillRequest)BeginActionRequest.Read(packet);

            Assert.That(request.Path, Is.Empty);
            Assert.That(request.SkillId, Is.EqualTo(28));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_event_writes_the_bytes_the_reference_server_accepted()
        {
            var request = new EventRequest(1, 1, 0xB00028C4, 0x03000000, 1);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(EventHex)));
        }

        [Test]
        public void An_event_names_the_target_its_handle_and_the_event()
        {
            var packet = new PacketReader(Hex.Bytes(EventHex));

            var request = (EventRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(EventRequest.Action));
            Assert.That(request.TargetId, Is.EqualTo(0xB00028C4));
            Assert.That(request.TargetHandle, Is.EqualTo(0x03000000));
            Assert.That(request.EventId, Is.EqualTo(1));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_move_without_a_path_is_refused()
        {
            Assert.That(
                () => new MoveRequest(1, 1, null),
                Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void A_move_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => BeginActionRequest.Read(new PacketReader(Hex.Bytes(Header + MoveAction + "0010A36D0300"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void An_item_move_writes_the_source_slot_the_count_and_the_target_slot()
        {
            var request = new ItemMoveRequest(1, 1, 0, 20, 6);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(ItemMoveHex)));
        }

        [Test]
        public void An_item_move_names_the_source_slot_the_count_and_the_target_slot()
        {
            var packet = new PacketReader(Hex.Bytes(ItemMoveHex));

            var request = (ItemMoveRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(ItemMoveRequest.Action));
            Assert.That(request.SourceGridId, Is.EqualTo(0));
            Assert.That(request.Count, Is.EqualTo(20));
            Assert.That(request.TargetGridId, Is.EqualTo(6));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_item_move_with_part_of_a_stack_writes_the_part_as_its_count()
        {
            var request = new ItemMoveRequest(1, 1, 3, 7, 4);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(Header + ItemMoveAction + "0003" + "0007" + "0004")));
        }

        [Test]
        public void A_temporary_item_drag_writes_the_temporary_slot_the_count_and_the_bag_slot()
        {
            var request = new TemporaryKitbagDragRequest(1, 1, 2, 5, 7);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(TemporaryItemDragHex)));
        }

        [Test]
        public void A_temporary_item_drag_names_the_temporary_slot_the_count_and_the_bag_slot()
        {
            var packet = new PacketReader(Hex.Bytes(TemporaryItemDragHex));

            var request = (TemporaryKitbagDragRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(TemporaryKitbagDragRequest.Action));
            Assert.That(request.SourceGridId, Is.EqualTo(2));
            Assert.That(request.Count, Is.EqualTo(5));
            Assert.That(request.TargetGridId, Is.EqualTo(7));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_temporary_item_drag_to_the_first_free_bag_slot_writes_the_first_free_slot()
        {
            var request = new TemporaryKitbagDragRequest(1, 1, 2, 5, TemporaryKitbagDragRequest.FirstFreeGridId);

            Assert.That(WriteToBytes(request),
                Is.EqualTo(Hex.Bytes(Header + TemporaryItemDragAction + "0002" + "0005" + "FFFF")));
        }

        [Test]
        public void A_bank_move_writes_the_source_the_count_and_the_target()
        {
            var request = new BankMoveRequest(1, 1,
                new BankMove(BankMove.BagType, 4, 40, BankMove.BankType, 2));

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(BankMoveHex)));
        }

        [Test]
        public void A_bank_move_names_the_source_the_count_and_the_target()
        {
            var packet = new PacketReader(Hex.Bytes(BankMoveHex));

            var request = (BankMoveRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(26));
            Assert.That(request.Move.SourceType, Is.EqualTo(0));
            Assert.That(request.Move.SourceGridId, Is.EqualTo(4));
            Assert.That(request.Move.Count, Is.EqualTo(40));
            Assert.That(request.Move.TargetType, Is.EqualTo(1));
            Assert.That(request.Move.TargetGridId, Is.EqualTo(2));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_bank_close_writes_only_the_header()
        {
            Assert.That(WriteToBytes(new CloseBankRequest(1, 1)), Is.EqualTo(Hex.Bytes(BankCloseHex)));
        }

        [Test]
        public void A_bank_close_is_read_with_no_body()
        {
            var packet = new PacketReader(Hex.Bytes(BankCloseHex));

            Assert.That(BeginActionRequest.Read(packet), Is.InstanceOf<CloseBankRequest>());
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_guild_bank_request_writes_only_the_header()
        {
            Assert.That(WriteToBytes(new GuildBankRequest(1, 1)), Is.EqualTo(Hex.Bytes(GuildBankRequestHex)));
        }

        [Test]
        public void A_guild_bank_request_is_read_with_no_body()
        {
            var packet = new PacketReader(Hex.Bytes(GuildBankRequestHex));

            Assert.That(BeginActionRequest.Read(packet), Is.InstanceOf<GuildBankRequest>());
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_item_use_writes_the_bag_slot_and_the_target()
        {
            var request = new ItemUseRequest(1, 1, 5, ItemUseRequest.FirstFreeLink);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(ItemUseHex)));
        }

        [Test]
        public void An_item_use_names_the_bag_slot_and_the_target()
        {
            var packet = new PacketReader(Hex.Bytes(ItemUseHex));

            var request = (ItemUseRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(ItemUseRequest.Action));
            Assert.That(request.GridId, Is.EqualTo(5));
            Assert.That(request.TargetGridId, Is.EqualTo(-1));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_item_use_into_the_second_link_writes_its_own_target()
        {
            var request = new ItemUseRequest(1, 1, 5, ItemUseRequest.SecondLink);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(Header + ItemUseAction + "0005" + "FFFE")));
        }

        [Test]
        public void An_item_unfix_to_a_bag_slot_writes_the_link_and_the_slot_only()
        {
            var request = new ItemUnfixRequest(1, 1, 7, 12);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(ItemUnfixToSlotHex)));
        }

        [Test]
        public void An_item_unfix_to_a_bag_slot_names_the_link_and_the_slot()
        {
            var packet = new PacketReader(Hex.Bytes(ItemUnfixToSlotHex));

            var request = (ItemUnfixRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(ItemUnfixRequest.Action));
            Assert.That(request.LinkId, Is.EqualTo(7));
            Assert.That(request.GridId, Is.EqualTo(12));
            Assert.That(request.DropPosition, Is.Null);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_item_unfix_to_the_ground_writes_the_drop_position_after_the_ground_slot()
        {
            var request = new ItemUnfixRequest(1, 1, 2, new Point(224675, 282675));

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(ItemUnfixToGroundHex)));
        }

        [Test]
        public void An_item_unfix_to_the_ground_names_the_drop_position()
        {
            var packet = new PacketReader(Hex.Bytes(ItemUnfixToGroundHex));

            var request = (ItemUnfixRequest)BeginActionRequest.Read(packet);

            Assert.That(request.LinkId, Is.EqualTo(2));
            Assert.That(request.GridId, Is.EqualTo(ItemUnfixRequest.GroundGridId));
            Assert.That(request.DropPosition, Is.EqualTo(new Point(224675, 282675)));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_item_unfix_to_the_first_free_bag_slot_writes_no_position()
        {
            var request = new ItemUnfixRequest(1, 1, 0, ItemUnfixRequest.FirstFreeGridId);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(Header + ItemUnfixAction + "00" + "FFFF")));
        }

        [Test]
        public void An_item_unfix_to_the_ground_slot_without_a_position_is_refused()
        {
            Assert.That(
                () => new ItemUnfixRequest(1, 1, 0, ItemUnfixRequest.GroundGridId),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void An_item_throw_writes_the_bag_slot_the_count_and_the_drop_position()
        {
            var request = new ItemThrowRequest(1, 1, 4, 3, new Point(224675, 282675));

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(ItemThrowHex)));
        }

        [Test]
        public void An_item_throw_names_the_bag_slot_the_count_and_the_drop_position()
        {
            var packet = new PacketReader(Hex.Bytes(ItemThrowHex));

            var request = (ItemThrowRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(ItemThrowRequest.Action));
            Assert.That(request.GridId, Is.EqualTo(4));
            Assert.That(request.Count, Is.EqualTo(3));
            Assert.That(request.DropPosition, Is.EqualTo(new Point(224675, 282675)));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_item_delete_writes_the_bag_slot()
        {
            var request = new ItemDeleteRequest(1, 1, 5);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(ItemDeleteHex)));
        }

        [Test]
        public void An_item_delete_names_the_bag_slot()
        {
            var packet = new PacketReader(Hex.Bytes(ItemDeleteHex));

            var request = (ItemDeleteRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(ItemDeleteRequest.Action));
            Assert.That(request.GridId, Is.EqualTo(5));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_stop_state_writes_the_state_id()
        {
            var request = new StopStateRequest(1, 1, 43);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(StopStealthHex)));
        }

        [Test]
        public void A_stop_state_names_the_state_id()
        {
            var packet = new PacketReader(Hex.Bytes(StopStealthHex));

            var request = (StopStateRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(StopStateRequest.Action));
            Assert.That(request.StateId, Is.EqualTo(43));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_shortcut_writes_the_slot_index_the_type_and_the_grid_id()
        {
            var request = new ShortcutRequest(1, 1, 5, 2, 475);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(ShortcutHex)));
        }

        [Test]
        public void A_shortcut_names_the_slot_index_the_type_and_the_grid_id()
        {
            var packet = new PacketReader(Hex.Bytes(ShortcutHex));

            var request = (ShortcutRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(ShortcutRequest.Action));
            Assert.That(request.Index, Is.EqualTo(5));
            Assert.That(request.Type, Is.EqualTo(2));
            Assert.That(request.GridId, Is.EqualTo(475));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_pose_writes_the_angle_and_the_pose()
        {
            var request = new SkillPoseRequest(1, 1, 90, 16);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(SkillPoseHex)));
        }

        [Test]
        public void A_skill_pose_names_the_angle_and_the_pose()
        {
            var packet = new PacketReader(Hex.Bytes(SkillPoseHex));

            var request = (SkillPoseRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(SkillPoseRequest.Action));
            Assert.That(request.Angle, Is.EqualTo(90));
            Assert.That(request.Pose, Is.EqualTo(16));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_lean_writes_the_pose_the_angle_the_anchor_and_the_height()
        {
            var request = new LeanRequest(1, 1, 30, 90, new Point(1100, 2000), 350);

            Assert.That(WriteToBytes(request), Is.EqualTo(Hex.Bytes(LeanHex)));
        }

        [Test]
        public void A_lean_names_the_pose_the_angle_the_anchor_and_the_height()
        {
            var packet = new PacketReader(Hex.Bytes(LeanHex));

            var request = (LeanRequest)BeginActionRequest.Read(packet);

            Assert.That(request.ActionType, Is.EqualTo(LeanRequest.Action));
            Assert.That(request.Pose, Is.EqualTo(30));
            Assert.That(request.Angle, Is.EqualTo(90));
            Assert.That(request.Position, Is.EqualTo(new Point(1100, 2000)));
            Assert.That(request.Height, Is.EqualTo(350));
            Assert.That(packet.Remaining, Is.Zero);
        }

        private static byte[] WriteToBytes(BeginActionRequest request)
        {
            var packet = new PacketWriter();
            request.Write(packet);

            return packet.ToArray();
        }
    }
}
