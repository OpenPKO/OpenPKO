using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class CharacterTradeNoticeTests
    {
        private const string CapturedRequestBytes = "032C" + "00" + "00000016";

        private const string CapturedCancelBytes = "032D" + "00000016";

        private const string CapturedPageBytes = "032F" + "00" + "00000017" + "00000016";

        private const uint RequesterId = 0x16;

        private const uint AcceptorId = 0x17;

        [Test]
        public void A_trade_request_notice_is_its_sub_command_the_trade_type_and_the_world_id_of_the_requester()
        {
            var notice = CharacterTradeRequestNotice.Read(new PacketReader(Hex.Bytes(CapturedRequestBytes)));

            Assert.That(notice.Type, Is.EqualTo(CharacterTradeType.Character));
            Assert.That(notice.RequesterId, Is.EqualTo(RequesterId));
        }

        [Test]
        public void A_trade_cancel_notice_is_its_sub_command_and_the_world_id_of_the_player_who_cancels()
        {
            var notice = CharacterTradeCancelNotice.Read(new PacketReader(Hex.Bytes(CapturedCancelBytes)));

            Assert.That(notice.CancellerId, Is.EqualTo(RequesterId));
        }

        [Test]
        public void A_trade_page_notice_is_its_sub_command_the_trade_type_the_acceptor_and_the_requester()
        {
            var notice = CharacterTradePageNotice.Read(new PacketReader(Hex.Bytes(CapturedPageBytes)));

            Assert.That(notice.Type, Is.EqualTo(CharacterTradeType.Character));
            Assert.That(notice.AcceptorId, Is.EqualTo(AcceptorId));
            Assert.That(notice.RequesterId, Is.EqualTo(RequesterId));
        }

        [Test]
        public void Each_trade_notice_writes_what_it_reads()
        {
            Assert.That(Write(new CharacterTradeRequestNotice(CharacterTradeType.Character, RequesterId).Write),
                Is.EqualTo(Hex.Bytes(CapturedRequestBytes)));
            Assert.That(Write(new CharacterTradeCancelNotice(RequesterId).Write), Is.EqualTo(Hex.Bytes(CapturedCancelBytes)));
            Assert.That(Write(new CharacterTradePageNotice(CharacterTradeType.Character, AcceptorId, RequesterId).Write),
                Is.EqualTo(Hex.Bytes(CapturedPageBytes)));
        }

        [Test]
        public void A_trade_notice_with_another_sub_command_throws()
        {
            Assert.That(() => CharacterTradeRequestNotice.Read(new PacketReader(Hex.Bytes(CapturedCancelBytes))),
                Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => CharacterTradeCancelNotice.Read(new PacketReader(Hex.Bytes(CapturedPageBytes))),
                Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => CharacterTradePageNotice.Read(new PacketReader(Hex.Bytes(CapturedRequestBytes))),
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
