using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class CreateCharacterRequestTests
    {
        private const string CharacterName = "Kestrel";
        private const string Birthplace = "Argent City";
        private const int TypeId = 1;
        private const int HairId = 2003;
        private const int FaceId = 2556;

        private const string RequestBytes =
            "0008" + "4B65737472656C" + "00"
            + "000C" + "417267656E74204369747900"
            + "00000001"
            + "000007D3"
            + "000009FC";

        [Test]
        public void A_request_is_the_name_the_birthplace_and_three_big_endian_ids()
        {
            Assert.That(WriteToBytes(new CreateCharacterRequest(CharacterName, Birthplace, TypeId, HairId, FaceId)),
                Is.EqualTo(Hex.Bytes(RequestBytes)));
        }

        [Test]
        public void A_request_reads_its_fields_in_the_order_the_group_server_reads_them()
        {
            var read = CreateCharacterRequest.Read(new PacketReader(Hex.Bytes(RequestBytes)));

            Assert.That(read.CharacterName, Is.EqualTo(CharacterName));
            Assert.That(read.Birthplace, Is.EqualTo(Birthplace));
            Assert.That(read.TypeId, Is.EqualTo(TypeId));
            Assert.That(read.HairId, Is.EqualTo(HairId));
            Assert.That(read.FaceId, Is.EqualTo(FaceId));
        }

        [Test]
        public void A_request_with_no_face_throws()
        {
            Assert.That(
                () => CreateCharacterRequest.Read(new PacketReader(Hex.Bytes(RequestBytes[..^8]))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_request_with_no_name_throws()
        {
            Assert.That(() => new CreateCharacterRequest(null, Birthplace, TypeId, HairId, FaceId),
                Throws.InstanceOf<ArgumentNullException>());
        }

        private static byte[] WriteToBytes(CreateCharacterRequest request)
        {
            var packet = new PacketWriter();
            request.Write(packet);

            return packet.ToArray();
        }
    }
}
