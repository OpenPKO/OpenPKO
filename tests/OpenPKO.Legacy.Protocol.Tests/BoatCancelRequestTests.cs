using NUnit.Framework;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Tests
{
    public class BoatCancelRequestTests
    {
        [Test]
        public void A_cancel_has_no_body()
        {
            var packet = new PacketWriter();
            new BoatCancelRequest().Write(packet);

            Assert.That(packet.ToArray(), Is.Empty);
        }

        [Test]
        public void A_cancel_reads_from_no_bytes()
        {
            Assert.That(BoatCancelRequest.Read(new PacketReader(new byte[0])), Is.Not.Null);
        }
    }
}
