using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GuildBankGoldTests
    {
        private const string DepositOfOneThousand = "01" + "01" + "000003E8";

        private const string WithdrawalOfTwoBillion = "01" + "00" + "77359400";

        // TODO: replace with captured server bytes of the vault gold.
        private const string NoGold = "0002" + "3000";

        private const string MoreThanFourBytes = "000B" + "34323934393637323936" + "00";

        private const string MostGold = "0014" + "39323233333732303336383534373735383037" + "00";

        [TestCase(true, 1_000, DepositOfOneThousand)]
        [TestCase(false, 2_000_000_000, WithdrawalOfTwoBillion)]
        public void A_gold_request_writes_the_gold_form_the_action_and_the_gold(bool isDeposit, int gold, string hex)
        {
            var packet = new PacketWriter();

            new GuildBankGoldRequest(isDeposit, gold).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [TestCase(DepositOfOneThousand, true, 1_000)]
        [TestCase(WithdrawalOfTwoBillion, false, 2_000_000_000)]
        public void A_gold_request_reads_what_it_writes(string hex, bool isDeposit, int gold)
        {
            var packet = new PacketReader(Hex.Bytes(hex));

            var request = GuildBankGoldRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.IsDeposit, Is.EqualTo(isDeposit));
            Assert.That(request.Gold, Is.EqualTo(gold));
        }

        [TestCase("00" + "01" + "000003E8")]
        [TestCase("01" + "02" + "000003E8")]
        public void An_item_form_and_an_unknown_action_are_not_read_as_a_gold_request(string hex)
        {
            Assert.That(() => GuildBankGoldRequest.Read(new PacketReader(Hex.Bytes(hex))),
                Throws.TypeOf<InvalidDataException>());
        }

        [TestCase(NoGold, 0L)]
        [TestCase(MoreThanFourBytes, 4_294_967_296L)]
        [TestCase(MostGold, 9_223_372_036_854_775_807L)]
        public void A_gold_notice_reads_the_decimal_string_and_writes_it_back(string hex, long gold)
        {
            var packet = new PacketReader(Hex.Bytes(hex));
            var written = new PacketWriter();

            var notice = GuildBankGoldNotice.Read(packet);
            notice.Write(written);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(notice.Gold, Is.EqualTo(gold));
            Assert.That(written.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [TestCase("")]
        [TestCase("-1")]
        [TestCase("1,000")]
        [TestCase("9223372036854775808")]
        public void A_gold_notice_with_no_readable_gold_is_invalid(string gold)
        {
            var packet = new PacketWriter();

            packet.WriteString(gold);

            Assert.That(() => GuildBankGoldNotice.Read(new PacketReader(packet.ToArray())),
                Throws.TypeOf<InvalidDataException>());
        }
    }
}
