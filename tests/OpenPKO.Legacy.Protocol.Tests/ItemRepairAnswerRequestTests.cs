using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemRepairAnswerRequestTests
    {
        [TestCase(true, "01")]
        [TestCase(false, "00")]
        public void A_repair_answer_is_one_byte_with_one_for_yes(bool isYes, string hex)
        {
            var packet = new PacketWriter();

            new ItemRepairAnswerRequest(isYes).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [TestCase("01", true)]
        [TestCase("00", false)]
        [TestCase("07", true)]
        public void A_repair_answer_reads_any_byte_above_zero_as_yes(string hex, bool isYes)
        {
            Assert.That(ItemRepairAnswerRequest.Read(new PacketReader(Hex.Bytes(hex))).IsYes, Is.EqualTo(isYes));
        }

        [Test]
        public void A_repair_answer_with_no_bytes_throws()
        {
            Assert.That(() => ItemRepairAnswerRequest.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
