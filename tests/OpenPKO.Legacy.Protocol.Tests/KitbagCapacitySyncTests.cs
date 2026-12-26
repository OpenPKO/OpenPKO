using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class KitbagCapacitySyncTests
    {
        private const string CapacityOf28 = "0000271A" + "001C";

        [Test]
        public void A_sync_reads_the_world_id_and_the_capacity()
        {
            var packet = new PacketReader(Hex.Bytes(CapacityOf28));

            var sync = KitbagCapacitySync.Read(packet);

            Assert.That(sync.WorldId, Is.EqualTo(10010));
            Assert.That(sync.Capacity, Is.EqualTo(28));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_sync_writes_the_world_id_and_the_capacity()
        {
            var packet = new PacketWriter();

            new KitbagCapacitySync(10010, 28).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(CapacityOf28)));
        }

        [Test]
        public void A_sync_without_a_capacity_throws()
        {
            Assert.That(() => KitbagCapacitySync.Read(new PacketReader(Hex.Bytes("0000271A"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
