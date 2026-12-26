using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class SideInfoTests
    {
        private const string SideTwoOfCharacterFourHex = "00000004" + "02";

        [Test]
        public void A_side_info_names_the_character_and_its_side()
        {
            var packet = new PacketReader(Hex.Bytes(SideTwoOfCharacterFourHex));

            var info = SideInfo.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(info.WorldId, Is.EqualTo(4u));
            Assert.That(info.Side, Is.EqualTo(2));
        }

        [Test]
        public void A_side_info_writes_the_world_id_then_the_side()
        {
            var packet = new PacketWriter();

            new SideInfo(4, 2).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(SideTwoOfCharacterFourHex)));
        }

        [Test]
        public void A_side_info_with_no_side_throws()
        {
            Assert.That(() => SideInfo.Read(new PacketReader(Hex.Bytes("00000004"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_side_info_with_no_bytes_throws()
        {
            Assert.That(() => SideInfo.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
