using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemForgeAnswerRequestTests
    {
        [TestCase(true, "01")]
        [TestCase(false, "00")]
        public void A_forge_answer_is_one_for_yes_and_zero_for_no(bool isYes, string bytes)
        {
            var packet = new PacketWriter();

            new ItemForgeAnswerRequest(isYes).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(bytes)));
        }

        [TestCase("01", true)]
        [TestCase("00", false)]
        [TestCase("02", true)]
        public void A_forge_answer_reads_each_byte_but_zero_as_yes(string bytes, bool isYes)
        {
            Assert.That(ItemForgeAnswerRequest.Read(new PacketReader(Hex.Bytes(bytes))).IsYes, Is.EqualTo(isYes));
        }
    }
}
