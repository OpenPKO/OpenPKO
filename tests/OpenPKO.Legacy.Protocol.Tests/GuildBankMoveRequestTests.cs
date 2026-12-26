using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildBankMoveRequestTests
    {
        private const string FortyFromFifthBagSlotToThirdGuildBankSlot =
            "00" + "00" + "0004" + "0028" + "01" + "0002";

        private const string GoldDeposit = "01" + "01" + "000003E8";

        [Test]
        public void A_guild_bank_move_writes_the_item_form_and_the_fields_of_a_bank_move()
        {
            var packet = new PacketWriter();

            new GuildBankMoveRequest(new BankMove(BankMove.BagType, 4, 40, BankMove.BankType, 2)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(FortyFromFifthBagSlotToThirdGuildBankSlot)));
        }

        [Test]
        public void A_guild_bank_move_reads_what_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes(FortyFromFifthBagSlotToThirdGuildBankSlot));

            var move = GuildBankMoveRequest.Read(packet).Move;

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(move.SourceType, Is.EqualTo(0));
            Assert.That(move.SourceGridId, Is.EqualTo(4));
            Assert.That(move.Count, Is.EqualTo(40));
            Assert.That(move.TargetType, Is.EqualTo(1));
            Assert.That(move.TargetGridId, Is.EqualTo(2));
        }

        [Test]
        public void The_gold_form_is_not_read_as_a_move()
        {
            Assert.That(() => GuildBankMoveRequest.Read(new PacketReader(Hex.Bytes(GoldDeposit))),
                Throws.TypeOf<InvalidDataException>());
        }
    }
}
