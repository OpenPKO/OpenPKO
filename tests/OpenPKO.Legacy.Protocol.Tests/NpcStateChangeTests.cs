using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class NpcStateChangeTests
    {
        private const string SennaWithQuestToDeliver = "B00028DC" + "02";

        [Test]
        public void A_pinned_npc_state_change_reads_the_npc_id_and_the_state_bits()
        {
            var packet = new PacketReader(Hex.Bytes(SennaWithQuestToDeliver));

            var change = NpcStateChange.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(change.NpcId, Is.EqualTo(2_952_800_476u));
            Assert.That(change.NpcState, Is.EqualTo(2));
        }

        [Test]
        public void An_npc_state_change_writes_the_fields_in_the_order_it_reads_them()
        {
            var packet = new PacketWriter();

            new NpcStateChange(2_952_800_476u, 2).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SennaWithQuestToDeliver)));
        }

        [Test]
        public void An_npc_state_change_with_no_state_byte_throws()
        {
            Assert.That(
                () => NpcStateChange.Read(new PacketReader(Hex.Bytes("B00028DC"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
