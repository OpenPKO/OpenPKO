using NUnit.Framework;
using Top.Legacy.Protocol.Messages.CharacterTrade;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Tests
{
    public class CharacterTradeRequestTests
    {
        [Test]
        public void A_trade_request_is_the_trade_type_and_the_world_id_of_the_target()
        {
            var packet = new PacketWriter();

            new CharacterTradeRequest(CharacterTradeType.Character, 0xB00028CA).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00" + "B00028CA")));
        }

        [Test]
        public void A_trade_request_reads_what_it_writes()
        {
            var request = CharacterTradeRequest.Read(new PacketReader(Hex.Bytes("01" + "B00028CA")));

            Assert.That(request.Type, Is.EqualTo(CharacterTradeType.Boat));
            Assert.That(request.TargetId, Is.EqualTo(0xB00028CA));
        }

        [Test]
        public void A_trade_accept_is_the_trade_type_and_the_world_id_of_the_requester()
        {
            var packet = new PacketWriter();

            new CharacterTradeAccept(CharacterTradeType.Character, 0xB00028CA).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00" + "B00028CA")));
            Assert.That(CharacterTradeAccept.Read(new PacketReader(packet.ToArray())).RequesterId,
                Is.EqualTo(0xB00028CA));
        }

        [Test]
        public void A_trade_cancel_is_the_trade_type_and_the_world_id_of_the_other_player()
        {
            var packet = new PacketWriter();

            new CharacterTradeCancel(CharacterTradeType.Character, 0xB00028CA).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00" + "B00028CA")));
            Assert.That(CharacterTradeCancel.Read(new PacketReader(packet.ToArray())).PartnerId,
                Is.EqualTo(0xB00028CA));
        }
    }
}
