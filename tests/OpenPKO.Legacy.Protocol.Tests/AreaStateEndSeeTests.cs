using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class AreaStateEndSeeTests
    {
        private const string CellHex = "04570A2C";

        [Test]
        public void An_end_see_reads_the_cell()
        {
            var packet = new PacketReader(Hex.Bytes(CellHex));

            var gone = AreaStateEndSee.Read(packet);

            Assert.That(gone.CellX, Is.EqualTo(0x0457));
            Assert.That(gone.CellY, Is.EqualTo(0x0A2C));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void An_end_see_writes_back_the_bytes_it_read()
        {
            var packet = new PacketWriter();

            AreaStateEndSee.Read(new PacketReader(Hex.Bytes(CellHex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(CellHex)));
        }

        [Test]
        public void An_end_see_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => AreaStateEndSee.Read(new PacketReader(Hex.Bytes("0457"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
