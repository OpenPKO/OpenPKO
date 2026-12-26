using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class MissionLogTests
    {
        private const string LogBytes = "02" + "04D2" + "00" + "0010" + "01";

        [Test]
        public void A_mission_log_reads_each_mission_id_and_state()
        {
            var packet = new PacketReader(Hex.Bytes(LogBytes));

            var log = MissionLog.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(log.Entries.Select(entry => entry.Id), Is.EqualTo(new ushort[] { 1234, 16 }));
            Assert.That(log.Entries.Select(entry => entry.State),
                Is.EqualTo(new[] { MissionLog.Pending, MissionLog.Complete }));
        }

        [Test]
        public void A_mission_log_writes_the_count_then_each_id_and_state()
        {
            var packet = new PacketWriter();

            MissionLog.Read(new PacketReader(Hex.Bytes(LogBytes))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(LogBytes)));
        }

        [Test]
        public void A_mission_log_change_reads_the_id_and_the_state()
        {
            var packet = new PacketReader(Hex.Bytes("04D2" + "01"));

            var change = MissionLogChange.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(change.Id, Is.EqualTo(1234));
            Assert.That(change.State, Is.EqualTo(MissionLog.Complete));
        }

        [Test]
        public void A_mission_log_change_with_the_log_index_first_reads_the_id_and_the_state_after_it()
        {
            var packet = new PacketReader(Hex.Bytes("03" + "04D2" + "02"));

            var change = MissionLogChange.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(change.Id, Is.EqualTo(1234));
            Assert.That(change.State, Is.EqualTo(MissionLog.Failure));
        }

        [Test]
        public void A_mission_log_change_writes_the_id_then_the_state()
        {
            var packet = new PacketWriter();

            new MissionLogChange(1234, MissionLog.Complete).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("04D2" + "01")));
        }

        [Test]
        public void A_mission_log_add_reads_and_writes_the_id_then_the_state()
        {
            var packet = new PacketWriter();
            new MissionLogAdd(1234, MissionLog.Pending).Write(packet);

            var add = MissionLogAdd.Read(new PacketReader(Hex.Bytes("04D2" + "00")));

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("04D2" + "00")));
            Assert.That(add.Id, Is.EqualTo(1234));
            Assert.That(add.State, Is.EqualTo(MissionLog.Pending));
        }

        [Test]
        public void A_mission_log_clear_reads_and_writes_the_id()
        {
            var packet = new PacketWriter();
            new MissionLogClear(1234).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("04D2")));
            Assert.That(MissionLogClear.Read(new PacketReader(Hex.Bytes("04D2"))).Id, Is.EqualTo(1234));
        }

        [Test]
        public void A_trigger_action_reads_the_type_the_id_the_count_and_the_current_count()
        {
            var packet = new PacketReader(Hex.Bytes("02" + "0064" + "0005" + "0003"));

            var action = TriggerAction.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(action.Type, Is.EqualTo(TriggerAction.Kill));
            Assert.That(action.Id, Is.EqualTo(100));
            Assert.That(action.Count, Is.EqualTo(5));
            Assert.That(action.CurrentCount, Is.EqualTo(3));
        }

        [Test]
        public void A_trigger_action_writes_the_fields_in_the_order_it_reads_them()
        {
            var packet = new PacketWriter();

            new TriggerAction(TriggerAction.GetItem, 100, 5, 3).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("05" + "0064" + "0005" + "0003")));
        }
    }
}
