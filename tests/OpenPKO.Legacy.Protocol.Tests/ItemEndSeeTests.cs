using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemEndSeeTests
    {
        private const string PinnedPortalGoneHex = "B00028C4";

        [Test]
        public void A_pinned_item_end_names_the_world_id()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedPortalGoneHex));

            var gone = ItemEndSee.Read(packet);

            Assert.That(gone.WorldId, Is.EqualTo(0xB00028C4));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_item_end_writes_back_the_bytes_the_server_sent()
        {
            var packet = new PacketWriter();

            ItemEndSee.Read(new PacketReader(Hex.Bytes(PinnedPortalGoneHex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(PinnedPortalGoneHex)));
        }

        [Test]
        public void An_item_end_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => ItemEndSee.Read(new PacketReader(Hex.Bytes("B000"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
