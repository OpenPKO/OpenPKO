using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class CharacterTradeWindowNoticeTests
    {
        private const string CapturedStackToTradeBytes = "032E" + "00000016" + "04" + "0352" + "05" + "00" + "05"
            + "001F" + "0000" + "0000" + "0000" + "0000" + "00" + "01" + "01" + "00000000" + "00000000" + "00000000"
            + "00";

        private const string CapturedWeaponToTradeBytes = "032E" + "00000016" + "04" + "0001" + "06" + "11" + "01"
            + "0001" + "2710" + "2710" + "0000" + "0000" + "00" + "01" + "01" + "00000000" + "00000000" + "00000000"
            + "01" + "0022" + "0020" + "0023" + "0029" + "00000000" + "00000000" + "00000000";

        private const string CapturedShipDeedToTradeBytes = "032E" + "00000014" + "04" + "0F94" + "03" + "03" + "01"
            + "002B" + "01" + "0007" + "50726F626536" + "00" + "0006" + "0003" + "000003DC" + "00000FFA"
            + "000012FC" + "000004AD" + "000004B0" + "000000CA" + "0000012F" + "00000058" + "000001C2"
            + "00000064" + "03" + "18" + "00007332";

        private const string CapturedToBagBytes = "032E" + "00000016" + "03" + "05" + "00" + "00";

        private const string CapturedGoldBytes = "0333" + "00000016" + "000003E8" + "00";

        private const string CapturedLockBytes = "0330" + "00000016";

        private const string CapturedConfirmBytes = "0331" + "00000016";

        private const string CapturedSuccessBytes = "0332" + "07";

        private const uint PlayerId = 0x16;

        private const uint DeedOwnerId = 0x14;

        [Test]
        public void A_stack_to_trade_notice_is_the_item_the_slots_the_count_the_type_and_the_item_data()
        {
            var notice = CharacterTradeItemNotice.Read(new PacketReader(Hex.Bytes(CapturedStackToTradeBytes)));

            Assert.That(notice.CharacterId, Is.EqualTo(PlayerId));
            Assert.That(notice.Operation, Is.EqualTo(CharacterTradeOperation.ItemToTrade));
            Assert.That(notice.ItemId, Is.EqualTo(850));
            Assert.That(notice.BagSlot, Is.EqualTo(5));
            Assert.That(notice.TradeSlot, Is.EqualTo(0));
            Assert.That(notice.Count, Is.EqualTo(5));
            Assert.That(notice.ItemType, Is.EqualTo(31));
            Assert.That(notice.Item.Count, Is.EqualTo(5));
            Assert.That(notice.Item.IsValid, Is.True);
            Assert.That(notice.Item.IsTradable, Is.True);
            Assert.That(notice.Item.InstanceAttributes, Is.Null);
            Assert.That(notice.Boat, Is.Null);
        }

        [Test]
        public void A_weapon_to_trade_notice_carries_the_endure_and_the_instance_attributes()
        {
            var notice = CharacterTradeItemNotice.Read(new PacketReader(Hex.Bytes(CapturedWeaponToTradeBytes)));

            Assert.That(notice.ItemId, Is.EqualTo(1));
            Assert.That(notice.BagSlot, Is.EqualTo(6));
            Assert.That(notice.TradeSlot, Is.EqualTo(17));
            Assert.That(notice.Item.Endure, Is.EqualTo(new short[] { 10000, 10000 }));
            Assert.That(notice.Item.Forge, Is.EqualTo(0));
            Assert.That(notice.Item.InstanceId, Is.EqualTo(0));
            Assert.That(notice.Item.GetInstanceAttribute(34), Is.EqualTo(32));
            Assert.That(notice.Item.GetInstanceAttribute(35), Is.EqualTo(41));
        }

        [Test]
        public void A_ship_deed_to_trade_notice_carries_the_boat_data_in_place_of_the_item_data()
        {
            var notice = CharacterTradeItemNotice.Read(new PacketReader(Hex.Bytes(CapturedShipDeedToTradeBytes)));

            Assert.That(notice.CharacterId, Is.EqualTo(DeedOwnerId));
            Assert.That(notice.ItemId, Is.EqualTo(3988));
            Assert.That(notice.ItemType, Is.EqualTo(CharacterTradeItemNotice.BoatItemType));
            Assert.That(notice.Item, Is.Null);
            Assert.That(notice.Boat.BoatId, Is.EqualTo(6));
            Assert.That(notice.Boat.Level, Is.EqualTo(3));
            Assert.That(notice.Boat.Experience, Is.EqualTo(988));
            Assert.That(notice.Boat.MaxHp, Is.EqualTo(4860));
            Assert.That(notice.Boat.UsedCargoSlots, Is.EqualTo(3));
            Assert.That(notice.Boat.CargoCapacity, Is.EqualTo(24));
            Assert.That(notice.Boat.Price, Is.EqualTo(29490));
        }

        [Test]
        public void A_ship_deed_with_no_boat_data_is_the_deed_and_a_zero()
        {
            var packet = new PacketWriter();

            CharacterTradeItemNotice.BoatToTrade(DeedOwnerId, 3988, 3, 3, 1, null).Write(packet);

            var notice = CharacterTradeItemNotice.Read(new PacketReader(packet.ToArray()));

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("032E" + "00000014" + "04" + "0F94" + "03" + "03" + "01"
                                                              + "002B" + "00")));
            Assert.That(notice.ItemId, Is.EqualTo(3988));
            Assert.That(notice.Boat, Is.Null);
        }

        [Test]
        public void A_to_bag_notice_is_the_bag_slot_the_trade_slot_and_the_count()
        {
            var notice = CharacterTradeItemNotice.Read(new PacketReader(Hex.Bytes(CapturedToBagBytes)));

            Assert.That(notice.Operation, Is.EqualTo(CharacterTradeOperation.ItemToBag));
            Assert.That(notice.BagSlot, Is.EqualTo(5));
            Assert.That(notice.TradeSlot, Is.EqualTo(0));
            Assert.That(notice.Item, Is.Null);
        }

        [Test]
        public void A_trade_item_notice_with_another_operation_throws()
        {
            Assert.That(() => CharacterTradeItemNotice.Read(new PacketReader(Hex.Bytes("032E" + "00000016" + "05"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_money_notice_is_the_side_the_amount_and_the_currency()
        {
            var notice = CharacterTradeMoneyNotice.Read(new PacketReader(Hex.Bytes(CapturedGoldBytes)));

            Assert.That(notice.CharacterId, Is.EqualTo(PlayerId));
            Assert.That(notice.Amount, Is.EqualTo(1000));
            Assert.That(notice.Currency, Is.EqualTo(CharacterTradeCurrency.Gold));
        }

        [Test]
        public void A_lock_notice_and_a_confirm_notice_are_the_side_that_locks_or_confirms()
        {
            Assert.That(CharacterTradeValidateDataNotice.Read(new PacketReader(Hex.Bytes(CapturedLockBytes))).CharacterId,
                Is.EqualTo(PlayerId));
            Assert.That(CharacterTradeValidateNotice.Read(new PacketReader(Hex.Bytes(CapturedConfirmBytes))).CharacterId,
                Is.EqualTo(PlayerId));
        }

        [Test]
        public void A_result_notice_is_the_result_value()
        {
            var notice = CharacterTradeResultNotice.Read(new PacketReader(Hex.Bytes(CapturedSuccessBytes)));

            Assert.That(notice.Result, Is.EqualTo(CharacterTradeResultNotice.Success));
            Assert.That(notice.IsSuccess, Is.True);
            Assert.That(new CharacterTradeResultNotice(CharacterTradeResultNotice.Failure).IsSuccess, Is.False);
        }

        [TestCase(CapturedStackToTradeBytes)]
        [TestCase(CapturedWeaponToTradeBytes)]
        [TestCase(CapturedShipDeedToTradeBytes)]
        [TestCase(CapturedToBagBytes)]
        public void Each_trade_item_notice_writes_what_it_reads(string bytes)
        {
            Assert.That(Write(CharacterTradeItemNotice.Read(new PacketReader(Hex.Bytes(bytes))).Write),
                Is.EqualTo(Hex.Bytes(bytes)));
        }

        [Test]
        public void Each_other_trade_window_notice_writes_what_it_reads()
        {
            Assert.That(Write(CharacterTradeMoneyNotice.Read(new PacketReader(Hex.Bytes(CapturedGoldBytes))).Write),
                Is.EqualTo(Hex.Bytes(CapturedGoldBytes)));
            Assert.That(Write(new CharacterTradeValidateDataNotice(PlayerId).Write), Is.EqualTo(Hex.Bytes(CapturedLockBytes)));
            Assert.That(Write(new CharacterTradeValidateNotice(PlayerId).Write), Is.EqualTo(Hex.Bytes(CapturedConfirmBytes)));
            Assert.That(Write(new CharacterTradeResultNotice(CharacterTradeResultNotice.Success).Write),
                Is.EqualTo(Hex.Bytes(CapturedSuccessBytes)));
        }

        [Test]
        public void A_trade_window_notice_with_another_sub_command_throws()
        {
            Assert.That(() => CharacterTradeItemNotice.Read(new PacketReader(Hex.Bytes(CapturedGoldBytes))),
                Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => CharacterTradeMoneyNotice.Read(new PacketReader(Hex.Bytes(CapturedLockBytes))),
                Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => CharacterTradeValidateDataNotice.Read(new PacketReader(Hex.Bytes(CapturedConfirmBytes))),
                Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => CharacterTradeValidateNotice.Read(new PacketReader(Hex.Bytes(CapturedSuccessBytes))),
                Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => CharacterTradeResultNotice.Read(new PacketReader(Hex.Bytes(CapturedLockBytes))),
                Throws.InstanceOf<InvalidDataException>());
        }

        private static byte[] Write(System.Action<PacketWriter> write)
        {
            var packet = new PacketWriter();

            write(packet);

            return packet.ToArray();
        }
    }
}
