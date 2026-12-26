using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemForgeCanActionRequestTests
    {
        [Test]
        public void An_unlock_is_the_short_zero()
        {
            var packet = new PacketWriter();

            new ItemForgeCanActionRequest().Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("0000")));
        }

        [Test]
        public void An_unlock_reads_from_the_short_zero()
        {
            Assert.That(ItemForgeCanActionRequest.Read(new PacketReader(Hex.Bytes("0000"))), Is.Not.Null);
        }
    }
}
