using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemBeginSeeTests
    {
        private const string PortalWorldId = "B00028C4";

        private const string PortalBase =
            PortalWorldId + "03000000" + "000000C1" + "0002B9B6" + "000409F8" + "E269" + "0001" + "02" + "00000000";

        private const string PortalEvent = PortalWorldId + "02" + "0001" + "000100";

        private const string PinnedPortalHex = PortalBase + PortalEvent;

        [Test]
        public void A_pinned_portal_names_the_item_its_place_and_its_event()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedPortalHex));

            var seen = ItemBeginSee.Read(packet);

            Assert.That(seen.WorldId, Is.EqualTo(0xB00028C4));
            Assert.That(seen.Handle, Is.EqualTo(0x03000000));
            Assert.That(seen.ItemId, Is.EqualTo(193));
            Assert.That(seen.Position, Is.EqualTo(new Point(178614, 264696)));
            Assert.That(seen.Angle, Is.EqualTo(unchecked((short)0xE269)));
            Assert.That(seen.Count, Is.EqualTo(1));
            Assert.That(seen.AppearType, Is.EqualTo(2));
            Assert.That(seen.SourceId, Is.Zero);
            Assert.That(seen.Event.EntityId, Is.EqualTo(unchecked((int)0xB00028C4)));
            Assert.That(seen.Event.EventId, Is.EqualTo(1), "a portal");
            Assert.That(seen.Event.EventName, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_portal_writes_back_the_bytes_the_server_sent()
        {
            var packet = new PacketWriter();

            ItemBeginSee.Read(new PacketReader(Hex.Bytes(PinnedPortalHex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(PinnedPortalHex)));
        }

        [Test]
        public void An_item_that_runs_out_of_bytes_throws()
        {
            Assert.That(
                () => ItemBeginSee.Read(new PacketReader(Hex.Bytes(PortalBase))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
