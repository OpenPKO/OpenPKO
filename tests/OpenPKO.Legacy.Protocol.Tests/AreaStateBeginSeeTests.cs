using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class AreaStateBeginSeeTests
    {
        private const string HealingSpringWithPlaceholderHex = "0457" + "0A2C" + "02" + "00" + "02" + "03" + "0000000F" + "07";

        [Test]
        public void A_begin_see_reads_the_cell_and_each_entry_with_the_placeholder_as_id_zero()
        {
            var packet = new PacketReader(Hex.Bytes(HealingSpringWithPlaceholderHex));

            var seen = AreaStateBeginSee.Read(packet);

            Assert.That(seen.CellX, Is.EqualTo(0x0457));
            Assert.That(seen.CellY, Is.EqualTo(0x0A2C));
            Assert.That(seen.States, Has.Count.EqualTo(2));
            Assert.That(seen.States[0].Id, Is.Zero);
            Assert.That(seen.States[1].Id, Is.EqualTo(2));
            Assert.That(seen.States[1].Level, Is.EqualTo(3));
            Assert.That(seen.States[1].SourceWorldId, Is.EqualTo(15));
            Assert.That(seen.States[1].FightId, Is.EqualTo(7));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_begin_see_with_no_states_reads_the_cell_only()
        {
            var packet = new PacketReader(Hex.Bytes("FFFE000300"));

            var seen = AreaStateBeginSee.Read(packet);

            Assert.That(seen.CellX, Is.EqualTo(-2));
            Assert.That(seen.CellY, Is.EqualTo(3));
            Assert.That(seen.States, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_begin_see_writes_back_the_bytes_it_read()
        {
            var packet = new PacketWriter();

            AreaStateBeginSee.Read(new PacketReader(Hex.Bytes(HealingSpringWithPlaceholderHex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(HealingSpringWithPlaceholderHex)));
        }

        [Test]
        public void A_begin_see_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => AreaStateBeginSee.Read(new PacketReader(Hex.Bytes("04570A2C010203"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
