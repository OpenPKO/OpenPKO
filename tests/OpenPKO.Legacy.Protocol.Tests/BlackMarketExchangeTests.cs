using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BlackMarketExchangeTests
    {
        private const string TwoExchangesWithTimeValuesBytes =
            "0000002A" + "0002" + "0F95" + "0003" + "0C1C" + "0001" + "0005" + "0404" + "0002" + "0D81" + "000A" + "0000";

        private const string TwoExchangesBytes =
            "0000002A" + "0002" + "0F95" + "0003" + "0C1C" + "0001" + "0404" + "0002" + "0D81" + "000A";

        private const string RequestBytes =
            "0000002A" + "0033" + "0005" + "0F95" + "0003" + "0C1C" + "0001" + "0000";

        private const string DoneAnswerBytes = "01" + "0F95" + "0003" + "0C1C" + "0001";

        private const string FailedAnswerBytes = "00";

        [Test]
        public void An_exchange_list_with_time_values_reads_the_npc_id_and_each_exchange_with_its_time_value()
        {
            var packet = new PacketReader(Hex.Bytes(TwoExchangesWithTimeValuesBytes));

            var list = BlackMarketExchangeList.Read(packet, true);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(list.NpcId, Is.EqualTo(42u));
            Assert.That(list.Exchanges.Select(exchange => exchange.GiveItemId), Is.EqualTo(new[] { 3989, 1028 }));
            Assert.That(list.Exchanges.Select(exchange => exchange.GiveCount), Is.EqualTo(new[] { 3, 2 }));
            Assert.That(list.Exchanges.Select(exchange => exchange.ReceiveItemId), Is.EqualTo(new[] { 3100, 3457 }));
            Assert.That(list.Exchanges.Select(exchange => exchange.ReceiveCount), Is.EqualTo(new[] { 1, 10 }));
            Assert.That(list.Exchanges.Select(exchange => exchange.TimeValue), Is.EqualTo(new[] { 5, 0 }));
        }

        [Test]
        public void An_exchange_list_without_time_values_reads_each_exchange_with_time_value_zero()
        {
            var packet = new PacketReader(Hex.Bytes(TwoExchangesBytes));

            var list = BlackMarketExchangeList.Read(packet, false);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(list.Exchanges, Has.Count.EqualTo(2));
            Assert.That(list.Exchanges[1].ReceiveItemId, Is.EqualTo(3457));
            Assert.That(list.Exchanges.Select(exchange => exchange.TimeValue), Is.EqualTo(new[] { 0, 0 }));
        }

        [TestCase(TwoExchangesWithTimeValuesBytes, true)]
        [TestCase(TwoExchangesBytes, false)]
        public void An_exchange_list_writes_the_fields_it_reads(string bytes, bool hasTimeValues)
        {
            var list = BlackMarketExchangeList.Read(new PacketReader(Hex.Bytes(bytes)), hasTimeValues);
            var packet = new PacketWriter();

            list.Write(packet, hasTimeValues);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(bytes)));
        }

        [Test]
        public void An_exchange_request_is_the_npc_id_the_sub_command_the_time_value_the_items_the_counts_and_the_index()
        {
            var packet = new PacketWriter();
            new BlackMarketExchangeRequest(42, new BlackTrade(3989, 3, 3100, 1, 5), 0).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(RequestBytes)));
        }

        [Test]
        public void An_exchange_request_reads_the_fields_it_writes()
        {
            var packet = new PacketReader(Hex.Bytes(RequestBytes));

            var request = BlackMarketExchangeRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.Exchange, Is.EqualTo(new BlackTrade(3989, 3, 3100, 1, 5)));
            Assert.That(request.Index, Is.Zero);
        }

        [Test]
        public void A_done_answer_reads_the_exchange_with_no_time_value()
        {
            var packet = new PacketReader(Hex.Bytes(DoneAnswerBytes));

            var answer = BlackMarketExchangeAnswer.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(answer.IsDone, Is.True);
            Assert.That(answer.Exchange, Is.EqualTo(new BlackTrade(3989, 3, 3100, 1, 0)));
        }

        [Test]
        public void A_failed_answer_has_no_exchange()
        {
            var packet = new PacketReader(Hex.Bytes(FailedAnswerBytes));

            var answer = BlackMarketExchangeAnswer.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(answer.IsDone, Is.False);
            Assert.That(answer.Exchange, Is.Null);
        }

        [TestCase(DoneAnswerBytes)]
        [TestCase(FailedAnswerBytes)]
        public void An_answer_writes_the_fields_it_reads(string bytes)
        {
            var packet = new PacketWriter();

            BlackMarketExchangeAnswer.Read(new PacketReader(Hex.Bytes(bytes))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(bytes)));
        }
    }
}
