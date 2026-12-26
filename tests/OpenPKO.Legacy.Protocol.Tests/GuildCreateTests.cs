using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildCreateTests
    {
        [Test]
        public void A_create_ask_has_no_body()
        {
            var packet = new PacketWriter();

            new GuildCreateAskNotice().Write(packet);

            Assert.That(packet.ToArray(), Is.Empty);
        }

        [Test]
        public void A_confirmed_create_writes_1_the_name_and_the_password()
        {
            var packet = new PacketWriter();

            new GuildCreateAnswerRequest(true, "Crew", "pass").Write(packet);

            Assert.That(packet.ToArray(),
                Is.EqualTo(Hex.Bytes("01" + "0005" + "43726577" + "00" + "0005" + "70617373" + "00")));
        }

        [Test]
        public void A_cancelled_create_writes_0_and_two_empty_strings()
        {
            var packet = new PacketWriter();

            new GuildCreateAnswerRequest(false, string.Empty, string.Empty).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00" + "000100" + "000100")));
        }

        [Test]
        public void A_create_answer_reads_what_it_writes()
        {
            var packet = new PacketWriter();
            new GuildCreateAnswerRequest(true, "Crew", "pass").Write(packet);

            var answer = GuildCreateAnswerRequest.Read(new PacketReader(packet.ToArray()));

            Assert.That(answer.IsConfirmed, Is.True);
            Assert.That(answer.GuildName, Is.EqualTo("Crew"));
            Assert.That(answer.Password, Is.EqualTo("pass"));
        }
    }
}
