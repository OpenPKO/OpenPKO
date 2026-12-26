using System;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BeginForgeNoticeTests
    {
        [Test]
        public void A_forge_start_has_no_body()
        {
            var packet = new PacketWriter();

            new BeginForgeNotice().Write(packet);

            Assert.That(packet.ToArray(), Is.Empty);
        }

        [Test]
        public void A_forge_start_reads_from_no_bytes()
        {
            Assert.That(BeginForgeNotice.Read(new PacketReader(Array.Empty<byte>())), Is.Not.Null);
        }
    }
}
