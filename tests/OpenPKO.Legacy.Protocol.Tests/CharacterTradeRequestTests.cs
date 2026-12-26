using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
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

        [Test]
        public void A_trade_item_is_the_trade_type_the_other_player_the_operation_the_trade_slot_the_bag_slot_and_the_count()
        {
            var packet = new PacketWriter();

            new CharacterTradeItem(CharacterTradeType.Character, 0xB00028CA, CharacterTradeOperation.ItemToTrade, 17,
                5, 99).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00" + "B00028CA" + "04" + "11" + "05" + "63")));

            var item = CharacterTradeItem.Read(new PacketReader(packet.ToArray()));

            Assert.That(item.PartnerId, Is.EqualTo(0xB00028CA));
            Assert.That(item.Operation, Is.EqualTo(CharacterTradeOperation.ItemToTrade));
            Assert.That(item.TradeSlot, Is.EqualTo(17));
            Assert.That(item.BagSlot, Is.EqualTo(5));
            Assert.That(item.Count, Is.EqualTo(99));
        }

        [Test]
        public void A_trade_lock_and_a_trade_confirm_are_the_trade_type_and_the_other_player()
        {
            var lockPacket = new PacketWriter();
            var confirmPacket = new PacketWriter();

            new CharacterTradeValidateData(CharacterTradeType.Character, 0xB00028CA).Write(lockPacket);
            new CharacterTradeValidate(CharacterTradeType.Character, 0xB00028CA).Write(confirmPacket);

            Assert.That(lockPacket.ToArray(), Is.EqualTo(Hex.Bytes("00" + "B00028CA")));
            Assert.That(confirmPacket.ToArray(), Is.EqualTo(Hex.Bytes("00" + "B00028CA")));
            Assert.That(CharacterTradeValidateData.Read(new PacketReader(lockPacket.ToArray())).PartnerId,
                Is.EqualTo(0xB00028CA));
            Assert.That(CharacterTradeValidate.Read(new PacketReader(confirmPacket.ToArray())).PartnerId,
                Is.EqualTo(0xB00028CA));
        }

        [Test]
        public void A_trade_money_is_the_trade_type_the_other_player_the_operation_the_currency_and_the_amount()
        {
            var packet = new PacketWriter();

            new CharacterTradeMoney(CharacterTradeType.Character, 0xB00028CA, CharacterTradeOperation.MoneyToTrade,
                CharacterTradeCurrency.Gold, 1500000).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00" + "B00028CA" + "06" + "00" + "0016E360")));

            var money = CharacterTradeMoney.Read(new PacketReader(packet.ToArray()));

            Assert.That(money.Operation, Is.EqualTo(CharacterTradeOperation.MoneyToTrade));
            Assert.That(money.Currency, Is.EqualTo(CharacterTradeCurrency.Gold));
            Assert.That(money.Amount, Is.EqualTo(1500000));
        }
    }
}
