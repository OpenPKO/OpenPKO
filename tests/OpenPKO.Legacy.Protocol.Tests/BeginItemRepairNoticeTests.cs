using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BeginItemRepairNoticeTests
    {
        [Test]
        public void A_repair_start_has_no_body()
        {
            var packet = new PacketWriter();

            new BeginItemRepairNotice().Write(packet);

            Assert.That(packet.ToArray(), Is.Empty);
        }

        [Test]
        public void A_repair_start_reads_from_no_bytes()
        {
            Assert.That(BeginItemRepairNotice.Read(new PacketReader(Array.Empty<byte>())), Is.Not.Null);
        }
    }
}
