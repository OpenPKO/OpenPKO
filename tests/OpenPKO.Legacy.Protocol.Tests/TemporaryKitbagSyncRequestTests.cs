using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TemporaryKitbagSyncRequestTests
    {
        [Test]
        public void A_request_has_no_body()
        {
            var packet = new PacketWriter();
            new TemporaryKitbagSyncRequest().Write(packet);

            Assert.That(packet.ToArray(), Is.Empty);
        }

        [Test]
        public void A_request_reads_from_no_bytes()
        {
            Assert.That(TemporaryKitbagSyncRequest.Read(new PacketReader(new byte[0])), Is.Not.Null);
        }
    }
}
