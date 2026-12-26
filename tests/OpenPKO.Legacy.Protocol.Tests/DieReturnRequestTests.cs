using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class DieReturnRequestTests
    {
        private const byte CityType = 1;

        [Test]
        public void A_die_return_is_the_relive_type_and_nothing_else()
        {
            var packet = new PacketWriter();
            new DieReturnRequest(CityType).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("01")));
        }

        [Test]
        public void A_die_return_reads_the_relive_type()
        {
            Assert.That(DieReturnRequest.Read(new PacketReader(Hex.Bytes("05"))).ReliveType, Is.EqualTo(5));
        }

        [Test]
        public void A_die_return_with_no_bytes_throws()
        {
            Assert.That(
                () => DieReturnRequest.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
