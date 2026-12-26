using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ActionNoticeTests
    {
        private const string Header = "00000004" + "0000002A";

        private const string LookAction = "05";

        private const string MoveAction = "01";

        private const string SkillAction = "02";

        private const string KitbagAction = "06";

        private const string TemporaryKitbagAction = "1C";

        private const string BankAction = "1A";

        private const string GuildBankAction = "1E";

        private const string SkillTargetAction = "04";

        private const string SkillSourceAction = "03";

        private const string PinnedAttackStartHex = "0000000F" + "00000001" + SkillSourceAction + "01" + "0120" +
            "0000" + "00000026" + "000001EF" + "01" + "B0002F97" + "00034525" + "00040A20" + "0001" + "0000" + "00";

        private const string PinnedMonsterAttackStartHex = "B0002F9C" + "00000000" + SkillSourceAction + "01" +
            "00EB" + "0000" + "00000019" + "000007D0" + "01" + "0000000F" + "000345F2" + "00040A5F" + "0001" + "0000" +
            "00";

        private const string PinnedTargetDeadStopHex = "0000000F" + "00000001" + SkillSourceAction + "01" + "0120" +
            "0200" + "0001" + "00000026" + "000001EF" + "00" + "0000" + "0000" + "00";

        // TODO: replace with captured server bytes of an attack start that changes attributes and skill states.
        private const string AttackWithAttackerBlocks =
            "07" + "005A" + "0000" + "0000001C" + "000003E8" + "01" + "00000BC2" + "00035D00" + "00043E00" + "0000" +
            "0001" + "02" + "00000050" + "01" + "0A" + "02";

        // TODO: replace with captured server bytes of a fight stop on a point target.
        private const string StopOnAPoint =
            "07" + "005A" + "0200" + "0001" + "0000001C" + "000003E8" + "02" + "00035D00" + "00043E00" + "0000" +
            "0000" + "00";

        private const string ChangeCharacterAction = "11";

        private const string SkillPoseAction = "15";

        private const string LeanAction = "10";

        private const string PkControlAction = "16";

        private const string LeanOnAWallFacingNorth = "00" + "0000001F" + "00000000" + "0000044C" + "000007D0" + "0000007D";

        private const string PinnedLaunchChangeHex = "00000014" + "00000005" + "11" + "B0003364";

        private const string PinnedDockChangeHex = "B0003367" + "00000007" + "11" + "00000014";

        private const string ScorpionHit = "skill-target-scorpion-hit";

        private const string ScorpionKill = "skill-target-scorpion-kill";

        private const string LookChangeDurability = "look-change-durability";

        // TODO: replace with captured server bytes of a skill that a character casts on itself.
        private const string SelfHit =
            "01" + "0000" + "00" + "00" + "00" + "0000000B" + "00035CBD" + "00043D41" + "00000019" + "0000000B" +
            "00000000" + "0000" + "03" + "0001" + "02" + "00000020" + "00" + "00";

        // TODO: replace with captured server bytes of a hit with knock-back and skill states.
        private const string KnockBackWithStates =
            "01" + "0000" + "01" + "00" + "01" + "00035D00" + "00043E00" + "0000000B" + "00035CBD" + "00043D41" +
            "00000019" + "B00028CA" + "00000000" + "0000" + "03" + "0001" + "01" + "00000040" +
            "01" + "0012D687" + "01" + "0A" + "02" + "00002710" + "0012D600" +
            "01" + "0000" + "03" + "0001" + "02" + "00000050" + "01" + "0012D687" + "00";

        private const string PinnedKitbagLockedHex = "00000002" + "00000001" + "0F" + "0007";

        private const string KitbagSwitch = "05" + "0000" + "0121" + "00000BEE" + "0000" + "0001" + "2710" + "2710" +
            "0000" + "0000" + "00" + "01" + "01" + "00000000" + "00000000" + "00000000" + "00" + "0005" + "0000" + "FFFF";

        // TODO: replace with captured server bytes of a guild bank that has items.
        private const string GuildBankInitAsTheServerWriterWritesIt =
            "00" + "0030" +
            "0002" + "0737" + "00000000" + "0000" + "0028" + "0000" + "0000" + "0000" + "0000" + "00" + "01" + "01" +
            "00000000" + "00000000" + "00000000" + "00" +
            "FFFF";

        private const string GuildBankInitWithNoPermission = "00" + "0000" + "FFFF";

        private const string GuildBankChange = "0C" + "0002" + "0000" + "FFFF";

        // TODO: replace with captured server bytes of a bank that opens.
        private const string BankInitAsTheServerWriterWritesIt =
            "00" + "0003" +
            "0000" + "0121" + "00000BEE" + "0000" + "0001" + "2710" + "2710" + "0000" + "0000" + "00" + "01" + "01" +
            "00000000" + "00000000" + "00000000" + "00" +
            "0001" + "0000" +
            "0002" + "0737" + "00000000" + "0000" + "0028" + "0000" + "0000" + "0000" + "0000" + "00" + "01" + "00" +
            "00000000" + "00000000" + "00000000" + "00" +
            "FFFF";

        private const string BankChange = "0C" + "0001" + "0000" + "FFFF";

        private const string CapturedHeader = "00000004" + "00000001";

        private const string MovingBody = "0000" + "0010" + "BD5C0300" + "413D0400" + "3D5B0300" + "413D0400";

        private const string ArrivedBody = "0001" + "0001" + "0010" + "3D5B0300" + "413D0400" + "C95A0300" + "413D0400";

        private const string BlockedBody = "0002" + "0001" + "0010" + "BD5C0300" + "413D0400" + "BD5C0300" + "413D0400";

        private const string CancelledBody = "0004" + "0001" + "0010" + "6E5C0300" + "2B3C0400" + "AA5C0300" + "2B3C0400";

        private const string EmptyLink = "0000" + "00000000" + "0000";

        private const string UnchangedLink = "0000";

        private const string ShortSwordInRightHand =
            "0001" + "0000BEEF" + "0000" + "0032" + "0000" + "01" + "01" + "00000000";

        private static readonly string LookChange =
            "01" + "0001" + "00" + "07D0" +
            string.Concat(Enumerable.Repeat(UnchangedLink, 9)) + ShortSwordInRightHand +
            string.Concat(Enumerable.Repeat(UnchangedLink, 24));

        [Test]
        public void A_look_action_names_the_character_and_carries_its_look()
        {
            var packet = new PacketReader(Hex.Bytes(Header + LookAction + LookChange));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(4));
            Assert.That(notice.PacketId, Is.EqualTo(42));
            Assert.That(notice.ActionType, Is.EqualTo(LookNotice.Action));
            var look = ((LookNotice)notice).Look;
            Assert.That(look.HairId, Is.EqualTo(2000));
            Assert.That(look.Links[9].Id, Is.EqualTo(1), "the right hand holds the short sword");
            Assert.That(look.Links.Count(link => !link.IsEmpty), Is.EqualTo(1));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_durability_change_reads_the_changed_link_and_two_bytes_for_each_unchanged_link()
        {
            var packet = new PacketReader(Fixtures.ReadPacket(LookChangeDurability));

            var look = ((LookNotice)ActionNotice.Read(packet)).Look;

            Assert.That(look.IsItemDataSync, Is.True);
            Assert.That(look.HairId, Is.EqualTo(2000));
            Assert.That(look.Links[0].Id, Is.EqualTo(1115));
            Assert.That(look.Links[0].Endure[0], Is.EqualTo(19995));
            Assert.That(look.Links[0].Energy[0], Is.EqualTo(7000));
            Assert.That(look.Links[0].IsValid, Is.True);
            Assert.That(look.Links.Count(link => !link.IsEmpty), Is.EqualTo(1));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_durability_change_writes_back_the_bytes_the_server_sent()
        {
            var bytes = Fixtures.ReadPacket(LookChangeDurability);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_look_action_writes_back_the_bytes_it_was_read_from()
        {
            var bytes = Hex.Bytes(Header + LookAction + LookChange);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_move_action_that_goes_on_carries_the_points_travelled_and_no_stop_state()
        {
            var packet = new PacketReader(Hex.Bytes(CapturedHeader + MoveAction + MovingBody));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(4));
            Assert.That(notice.PacketId, Is.EqualTo(1));
            Assert.That(notice.ActionType, Is.EqualTo(MoveNotice.Action));
            var move = ((MoveNotice)notice).Move;
            Assert.That(move.State, Is.Zero);
            Assert.That(move.StopState, Is.Null);
            Assert.That(move.Points, Is.EqualTo(new[] { new Point(220349, 277825), new Point(219965, 277825) }));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_move_action_that_ends_carries_the_state_it_ends_with_and_the_state_to_stop_in()
        {
            var packet = new PacketReader(Hex.Bytes(CapturedHeader + MoveAction + ArrivedBody));

            var move = ((MoveNotice)ActionNotice.Read(packet)).Move;

            Assert.That(move.State, Is.EqualTo(1), "arrived");
            Assert.That(move.StopState, Is.EqualTo(1));
            Assert.That(move.Points, Is.EqualTo(new[] { new Point(219965, 277825), new Point(219849, 277825) }));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_move_action_that_hits_an_obstacle_ends_where_it_started_its_step()
        {
            var notice = ActionNotice.Read(new PacketReader(Hex.Bytes(CapturedHeader + MoveAction + BlockedBody)));

            var move = ((MoveNotice)notice).Move;
            Assert.That(move.State, Is.EqualTo(2), "blocked");
            Assert.That(move.StopState, Is.EqualTo(1));
            Assert.That(move.Points, Is.EqualTo(new[] { new Point(220349, 277825), new Point(220349, 277825) }));
        }

        [Test]
        public void A_move_action_that_an_end_action_stops_ends_cancelled_where_the_step_ended()
        {
            var notice = ActionNotice.Read(new PacketReader(Hex.Bytes(CapturedHeader + MoveAction + CancelledBody)));

            var move = ((MoveNotice)notice).Move;
            Assert.That(move.State, Is.EqualTo(4), "cancelled");
            Assert.That(move.StopState, Is.EqualTo(1));
            Assert.That(move.Points, Is.EqualTo(new[] { new Point(220270, 277547), new Point(220330, 277547) }));
        }

        [TestCase(MovingBody)]
        [TestCase(ArrivedBody)]
        [TestCase(BlockedBody)]
        [TestCase(CancelledBody)]
        public void A_move_action_writes_back_the_bytes_it_was_read_from(string body)
        {
            var bytes = Hex.Bytes(CapturedHeader + MoveAction + body);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_move_action_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => ActionNotice.Read(new PacketReader(Hex.Bytes(CapturedHeader + MoveAction + "0000" + "0010" + "BD5C0300"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void Another_action_is_read_up_to_its_type_and_carries_no_look_and_no_move()
        {
            var notice = ActionNotice.Read(new PacketReader(Hex.Bytes(Header + SkillAction + "0001")));

            Assert.That(notice.ActionType, Is.EqualTo(2));
            Assert.That(notice, Is.InstanceOf<UnreadActionNotice>());
        }

        [Test]
        public void A_kitbag_action_carries_the_changed_slots_of_the_main_bag()
        {
            var packet = new PacketReader(Hex.Bytes(Header + KitbagAction + KitbagSwitch));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.ActionType, Is.EqualTo(KitbagNotice.Action));
            var kitbag = ((KitbagNotice)notice).Kitbag;
            Assert.That(kitbag.Slots.Select(slot => slot.GridId), Is.EqualTo(new short[] { 0, 5 }));
            Assert.That(kitbag.Slots[0].Content.Id, Is.EqualTo(289));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_temporary_kitbag_action_carries_the_changed_slots_of_the_temporary_bag()
        {
            var packet = new PacketReader(Hex.Bytes(Header + TemporaryKitbagAction + KitbagSwitch));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.ActionType, Is.EqualTo(TemporaryKitbagNotice.Action));
            Assert.That(((TemporaryKitbagNotice)notice).Kitbag.Slots, Has.Count.EqualTo(2));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_bank_action_built_as_the_server_writes_an_init_has_the_capacity_and_each_slot()
        {
            var packet = new PacketReader(Hex.Bytes(Header + BankAction + BankInitAsTheServerWriterWritesIt));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(4));
            Assert.That(notice.ActionType, Is.EqualTo(BankNotice.Action));
            var kitbag = ((BankNotice)notice).Kitbag;
            Assert.That(kitbag.IsInit, Is.True);
            Assert.That(kitbag.Capacity, Is.EqualTo(3));
            Assert.That(kitbag.Slots.Select(slot => slot.GridId), Is.EqualTo(new short[] { 0, 1, 2 }));
            Assert.That(kitbag.Slots.Select(slot => slot.Content.Id), Is.EqualTo(new short[] { 289, 0, 1847 }));
            Assert.That(kitbag.Slots[2].Content.Count, Is.EqualTo(40));
            Assert.That(kitbag.Slots[2].Content.IsTradable, Is.False);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_bank_action_after_a_move_names_the_changed_slots_and_no_capacity()
        {
            var packet = new PacketReader(Hex.Bytes(Header + BankAction + BankChange));

            var kitbag = ((BankNotice)ActionNotice.Read(packet)).Kitbag;

            Assert.That(kitbag.Type, Is.EqualTo(12));
            Assert.That(kitbag.IsInit, Is.False);
            Assert.That(kitbag.Slots.Single().GridId, Is.EqualTo(1));
            Assert.That(kitbag.Slots.Single().Content.IsEmpty, Is.True);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase(BankInitAsTheServerWriterWritesIt)]
        [TestCase(BankChange)]
        public void A_bank_action_writes_back_the_bytes_it_was_read_from(string body)
        {
            var bytes = Hex.Bytes(Header + BankAction + body);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_guild_bank_action_built_as_the_server_writes_an_init_has_the_capacity_and_the_filled_slots()
        {
            var packet = new PacketReader(Hex.Bytes(Header + GuildBankAction + GuildBankInitAsTheServerWriterWritesIt));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.ActionType, Is.EqualTo(30));
            var kitbag = ((GuildBankNotice)notice).Kitbag;
            Assert.That(kitbag.IsInit, Is.True);
            Assert.That(kitbag.Capacity, Is.EqualTo(48));
            Assert.That(kitbag.Slots.Single().GridId, Is.EqualTo(2));
            Assert.That(kitbag.Slots.Single().Content.Id, Is.EqualTo(1847));
            Assert.That(kitbag.Slots.Single().Content.Count, Is.EqualTo(40));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_guild_bank_action_to_a_member_with_no_view_permission_has_the_capacity_0_and_no_slots()
        {
            var packet = new PacketReader(Hex.Bytes(Header + GuildBankAction + GuildBankInitWithNoPermission));

            var kitbag = ((GuildBankNotice)ActionNotice.Read(packet)).Kitbag;

            Assert.That(kitbag.IsInit, Is.True);
            Assert.That(kitbag.Capacity, Is.Zero);
            Assert.That(kitbag.Slots, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_guild_bank_action_after_a_move_names_the_changed_slots_and_no_capacity()
        {
            var packet = new PacketReader(Hex.Bytes(Header + GuildBankAction + GuildBankChange));

            var kitbag = ((GuildBankNotice)ActionNotice.Read(packet)).Kitbag;

            Assert.That(kitbag.Type, Is.EqualTo(12));
            Assert.That(kitbag.Slots.Single().GridId, Is.EqualTo(2));
            Assert.That(kitbag.Slots.Single().Content.IsEmpty, Is.True);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase(GuildBankInitAsTheServerWriterWritesIt)]
        [TestCase(GuildBankInitWithNoPermission)]
        [TestCase(GuildBankChange)]
        public void A_guild_bank_action_writes_back_the_bytes_it_was_read_from(string body)
        {
            var bytes = Hex.Bytes(Header + GuildBankAction + body);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [TestCase(KitbagAction)]
        [TestCase(TemporaryKitbagAction)]
        public void A_kitbag_action_writes_back_the_bytes_it_was_read_from(string action)
        {
            var bytes = Hex.Bytes(Header + action + KitbagSwitch);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_move_action_without_a_move_is_refused()
        {
            Assert.That(() => new MoveNotice(4, 42, null), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void An_item_failed_action_the_server_sent_for_a_move_in_a_locked_bag_carries_the_result()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedKitbagLockedHex));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(2));
            Assert.That(notice.PacketId, Is.EqualTo(1));
            Assert.That(notice.ActionType, Is.EqualTo(ItemFailedNotice.Action));
            Assert.That(((ItemFailedNotice)notice).Result, Is.EqualTo(7), "the kitbag is locked");
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_change_character_action_names_the_new_main_character()
        {
            var packet = new PacketReader(Hex.Bytes(Header + ChangeCharacterAction + "0000002B"));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(4));
            Assert.That(notice.ActionType, Is.EqualTo(ChangeCharacterNotice.Action));
            Assert.That(((ChangeCharacterNotice)notice).MainCharacterId, Is.EqualTo(43));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase(PinnedLaunchChangeHex, 0x14u, 0xB0003364u)]
        [TestCase(PinnedDockChangeHex, 0xB0003367u, 0x14u)]
        public void A_pinned_change_character_action_names_the_sender_and_the_new_main_character(string hex,
            uint worldId, uint mainCharacterId)
        {
            var packet = new PacketReader(Hex.Bytes(hex));

            var notice = (ChangeCharacterNotice)ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(worldId));
            Assert.That(notice.MainCharacterId, Is.EqualTo(mainCharacterId));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_change_character_action_writes_back_the_bytes_it_was_read_from()
        {
            var bytes = Hex.Bytes(Header + ChangeCharacterAction + "0000002B");
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_skill_pose_action_names_the_angle_and_the_pose()
        {
            var packet = new PacketReader(Hex.Bytes(Header + SkillPoseAction + "005A" + "0010"));

            var notice = (SkillPoseNotice)ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(4));
            Assert.That(notice.Angle, Is.EqualTo(90));
            Assert.That(notice.Pose, Is.EqualTo(16));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_pose_action_writes_back_the_bytes_it_was_read_from()
        {
            var bytes = Hex.Bytes(Header + SkillPoseAction + "005A" + "0001");
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_lean_action_with_state_0_names_the_pose_the_angle_the_anchor_and_the_height()
        {
            var packet = new PacketReader(Hex.Bytes(Header + LeanAction + LeanOnAWallFacingNorth));

            var notice = (LeanNotice)ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(4));
            Assert.That(notice.State, Is.EqualTo(0));
            Assert.That(notice.Pose, Is.EqualTo(31));
            Assert.That(notice.Angle, Is.EqualTo(0));
            Assert.That(notice.Position, Is.EqualTo(new Point(1100, 2000)));
            Assert.That(notice.Height, Is.EqualTo(125));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase(LeanOnAWallFacingNorth)]
        [TestCase("01")]
        public void A_lean_action_writes_back_the_bytes_it_was_read_from(string body)
        {
            var bytes = Hex.Bytes(Header + LeanAction + body);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_pk_control_action_carries_the_player_killing_bits()
        {
            var packet = new PacketReader(Hex.Bytes(Header + PkControlAction + "02"));

            var notice = (PkControlNotice)ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(4));
            Assert.That(notice.PkControl, Is.EqualTo(2));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pk_control_action_writes_back_the_bytes_it_was_read_from()
        {
            var bytes = Hex.Bytes(Header + PkControlAction + "05");
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_change_character_action_with_no_character_throws()
        {
            Assert.That(
                () => ActionNotice.Read(new PacketReader(Hex.Bytes(Header + ChangeCharacterAction + "0000"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void An_item_failed_action_writes_back_the_bytes_it_was_read_from()
        {
            var bytes = Hex.Bytes(PinnedKitbagLockedHex);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_skill_target_action_of_a_monster_hit_carries_the_hit_the_new_hp_and_the_monster_block()
        {
            var packet = new PacketReader(Fixtures.ReadPacket(ScorpionHit));

            var notice = ActionNotice.Read(packet);

            Assert.That(notice.WorldId, Is.EqualTo(20));
            Assert.That(notice.ActionType, Is.EqualTo(SkillTargetNotice.Action));
            var hit = (SkillTargetNotice)notice;
            Assert.That(hit.Fire.FightId, Is.EqualTo(1));
            Assert.That(hit.IsCritical, Is.False);
            Assert.That(hit.IsMissed, Is.False);
            Assert.That(hit.KnockBackPosition, Is.Null);
            Assert.That(hit.Fire.SourceId, Is.EqualTo(0xB0003297));
            Assert.That(hit.Fire.SourcePosition, Is.EqualTo(new Point(230000, 258000)));
            Assert.That(hit.Fire.SkillId, Is.EqualTo(25), "the normal attack");
            Assert.That(hit.Fire.SkillTarget, Is.EqualTo(new Point(20, 0x02002E3D)));
            Assert.That(hit.Fire.ExecutionTime, Is.EqualTo(1));
            Assert.That(hit.Target.FightState, Is.EqualTo(0x0010));
            Assert.That(hit.Target.IsDead, Is.False);
            Assert.That(hit.Target.AttributeType, Is.EqualTo(3), "attack");
            Assert.That(hit.Target.Attributes.Single().Id, Is.EqualTo(CharacterAttribute.Hp));
            Assert.That(hit.Target.Attributes.Single().Value, Is.EqualTo(7));
            Assert.That(hit.Target.SkillStates, Is.Null);
            Assert.That(hit.Source.FightState, Is.Zero);
            Assert.That(hit.Source.AttributeType, Is.EqualTo(3));
            Assert.That(hit.Source.Attributes, Is.Empty);
            Assert.That(hit.Source.SkillStates, Is.Null);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_target_action_that_kills_carries_the_dead_state_and_hp_below_zero()
        {
            var packet = new PacketReader(Fixtures.ReadPacket(ScorpionKill));

            var hit = (SkillTargetNotice)ActionNotice.Read(packet);

            Assert.That(hit.Target.FightState, Is.EqualTo(FightResult.DeadState));
            Assert.That(hit.Target.IsDead, Is.True);
            Assert.That(hit.Target.Attributes.Single().Value, Is.EqualTo(-11));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_target_action_that_a_character_casts_on_itself_has_no_source_block()
        {
            var packet = new PacketReader(Hex.Bytes(Header + SkillTargetAction + SelfHit));

            var hit = (SkillTargetNotice)ActionNotice.Read(packet);

            Assert.That(hit.Fire.SourceId, Is.EqualTo(11));
            Assert.That(hit.Target.Attributes.Single().Id, Is.EqualTo(CharacterAttribute.Sp));
            Assert.That(hit.Source, Is.Null);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_target_action_with_knock_back_carries_the_position_and_the_states_of_both_sides()
        {
            var packet = new PacketReader(Hex.Bytes(Header + SkillTargetAction + KnockBackWithStates));

            var hit = (SkillTargetNotice)ActionNotice.Read(packet);

            Assert.That(hit.IsCritical, Is.True);
            Assert.That(hit.KnockBackPosition, Is.EqualTo(new Point(220416, 278016)));
            Assert.That(hit.Target.SkillStates.ServerTime, Is.EqualTo(1234567));
            var state = hit.Target.SkillStates.States.Single();
            Assert.That(state.Id, Is.EqualTo(10));
            Assert.That(state.Level, Is.EqualTo(2));
            Assert.That(state.Duration, Is.EqualTo(10000));
            Assert.That(state.StartTime, Is.EqualTo(1234432));
            Assert.That(hit.Source.Attributes.Single().Id, Is.EqualTo(CharacterAttribute.Sp));
            Assert.That(hit.Source.Attributes.Single().Value, Is.EqualTo(80));
            Assert.That(hit.Source.SkillStates.States, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_attack_start_carries_the_fight_the_skill_the_skill_time_and_the_target()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedAttackStartHex));

            var source = (SkillSourceNotice)ActionNotice.Read(packet);

            Assert.That(source.WorldId, Is.EqualTo(15));
            Assert.That(source.FightId, Is.EqualTo(1));
            Assert.That(source.Angle, Is.EqualTo(288));
            Assert.That(source.FightState, Is.EqualTo(SkillSourceNotice.FightingState));
            Assert.That(source.SkillId, Is.EqualTo(38));
            Assert.That(source.SkillTime, Is.EqualTo(495));
            Assert.That(source.TargetType, Is.EqualTo(SkillSourceNotice.EntityTarget));
            Assert.That(source.TargetId, Is.EqualTo(0xB0002F97));
            Assert.That(source.TargetPosition, Is.EqualTo(new Point(214309, 264736)));
            Assert.That(source.ExecutionTime, Is.EqualTo(1));
            Assert.That(source.Attributes, Is.Empty);
            Assert.That(source.States, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_fight_stop_after_the_kill_carries_the_target_dead_state_and_no_target()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedTargetDeadStopHex));

            var source = (SkillSourceNotice)ActionNotice.Read(packet);

            Assert.That(source.FightState, Is.EqualTo(0x0200));
            Assert.That(source.StopState, Is.EqualTo(1));
            Assert.That(source.SkillId, Is.EqualTo(38));
            Assert.That(source.TargetType, Is.Zero);
            Assert.That(source.TargetId, Is.Zero);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_source_action_carries_the_attribute_and_skill_state_blocks_of_the_attacker()
        {
            var packet = new PacketReader(Hex.Bytes(Header + SkillSourceAction + AttackWithAttackerBlocks));

            var source = (SkillSourceNotice)ActionNotice.Read(packet);

            Assert.That(source.Attributes.Single().Id, Is.EqualTo(CharacterAttribute.Sp));
            Assert.That(source.Attributes.Single().Value, Is.EqualTo(80));
            Assert.That(source.States.Single().Id, Is.EqualTo(10));
            Assert.That(source.States.Single().Level, Is.EqualTo(2));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_source_action_on_a_point_carries_the_point_and_no_target_id()
        {
            var packet = new PacketReader(Hex.Bytes(Header + SkillSourceAction + StopOnAPoint));

            var source = (SkillSourceNotice)ActionNotice.Read(packet);

            Assert.That(source.TargetType, Is.EqualTo(SkillSourceNotice.PointTarget));
            Assert.That(source.TargetId, Is.Zero);
            Assert.That(source.TargetPosition, Is.EqualTo(new Point(220416, 278016)));
            Assert.That(source.Attributes, Is.Empty);
            Assert.That(source.States, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_source_state_count_above_the_bytes_left_reads_each_missing_byte_as_0_and_skips_id_0()
        {
            var packet = new PacketReader(Hex.Bytes(Header + SkillSourceAction + StopOnAPoint[..^2] + "03" + "0A" +
                                                    "02" + "0B"));

            var source = (SkillSourceNotice)ActionNotice.Read(packet);

            Assert.That(source.States.Select(state => (state.Id, state.Level)),
                Is.EqualTo(new[] { ((byte)10, (byte)2), ((byte)11, (byte)0) }));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_skill_source_state_count_below_the_bytes_left_reads_only_the_counted_pairs()
        {
            var packet = new PacketReader(Hex.Bytes(Header + SkillSourceAction + StopOnAPoint[..^2] + "01" + "0A" +
                                                    "02" + "0B" + "03"));

            var source = (SkillSourceNotice)ActionNotice.Read(packet);

            Assert.That(source.States.Select(state => (state.Id, state.Level)),
                Is.EqualTo(new[] { ((byte)10, (byte)2) }));
        }

        [TestCase(PinnedAttackStartHex)]
        [TestCase(PinnedMonsterAttackStartHex)]
        [TestCase(PinnedTargetDeadStopHex)]
        [TestCase(Header + SkillSourceAction + AttackWithAttackerBlocks)]
        [TestCase(Header + SkillSourceAction + StopOnAPoint)]
        public void A_skill_source_action_writes_back_the_bytes_it_was_read_from(string hex)
        {
            var bytes = Hex.Bytes(hex);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_skill_source_action_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => ActionNotice.Read(new PacketReader(Hex.Bytes(PinnedAttackStartHex[..^2]))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [TestCase(ScorpionHit)]
        [TestCase(ScorpionKill)]
        public void A_captured_skill_target_action_writes_back_the_bytes_it_was_read_from(string capture)
        {
            var bytes = Fixtures.ReadPacket(capture);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [TestCase(SelfHit)]
        [TestCase(KnockBackWithStates)]
        public void A_skill_target_action_writes_back_the_bytes_it_was_read_from(string body)
        {
            var bytes = Hex.Bytes(Header + SkillTargetAction + body);
            var packet = new PacketWriter();

            ActionNotice.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }

        [Test]
        public void A_skill_target_action_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => ActionNotice.Read(new PacketReader(Fixtures.ReadPacket(ScorpionKill)[..^1])),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_look_action_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => ActionNotice.Read(new PacketReader(Hex.Bytes(Header + LookAction + "01000100"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
