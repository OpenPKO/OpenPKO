using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TeamFightAnswerRequestTests
    {
        [TestCase(true, "01")]
        [TestCase(false, "00")]
        public void A_team_fight_answer_is_one_byte_with_one_for_yes(bool isYes, string hex)
        {
            var packet = new PacketWriter();

            new TeamFightAnswerRequest(isYes).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [TestCase("01", true)]
        [TestCase("00", false)]
        [TestCase("07", true)]
        public void A_team_fight_answer_reads_any_byte_above_zero_as_yes(string hex, bool isYes)
        {
            Assert.That(TeamFightAnswerRequest.Read(new PacketReader(Hex.Bytes(hex))).IsYes, Is.EqualTo(isYes));
        }

        [Test]
        public void A_team_fight_answer_with_no_bytes_throws()
        {
            Assert.That(() => TeamFightAnswerRequest.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
