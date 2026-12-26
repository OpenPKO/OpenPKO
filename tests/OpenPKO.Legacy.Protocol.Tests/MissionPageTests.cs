using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class MissionPageTests
    {
        private const string HerbsName = "0006" + "4865726273" + "00";

        private const string ItemNeed = "00" + "00C8" + "000A" + "03";

        private const string KillNeed = "01" + "0064" + "0005" + "02";

        private const string TextNeed = "05" + "0003" + "476F" + "00";

        private const string ItemPrize = "00" + "0F10" + "0002";

        private const string MoneyPrize = "01" + "01F4" + "0000";

        private const string Description = "0003" + "4869" + "00";

        private const string ContentBytes =
            "03" + ItemNeed + KillNeed + TextNeed + "00" + "02" + ItemPrize + MoneyPrize + Description;

        private const string AcceptPageBytes = "06" + "0000002A" + HerbsName + ContentBytes;

        [Test]
        public void A_mission_page_reads_the_command_the_npc_the_name_and_the_content()
        {
            var packet = new PacketReader(Hex.Bytes(AcceptPageBytes));

            var page = MissionPage.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(page.Command, Is.EqualTo(MissionPage.Accept));
            Assert.That(page.NpcId, Is.EqualTo(42u));
            Assert.That(page.Name, Is.EqualTo("Herbs"));
            Assert.That(page.Content.Description, Is.EqualTo("Hi"));
        }

        [Test]
        public void The_content_reads_item_and_kill_needs_with_the_id_the_count_and_the_current_count()
        {
            var needs = MissionPage.Read(new PacketReader(Hex.Bytes(AcceptPageBytes))).Content.Needs;

            Assert.That(needs.Select(need => need.Type),
                Is.EqualTo(new[] { MissionNeed.Item, MissionNeed.Kill, MissionNeed.Description }));
            Assert.That(needs[0].Id, Is.EqualTo(200));
            Assert.That(needs[0].Count, Is.EqualTo(10));
            Assert.That(needs[0].CurrentCount, Is.EqualTo(3));
            Assert.That(needs[1].Id, Is.EqualTo(100));
            Assert.That(needs[1].Count, Is.EqualTo(5));
            Assert.That(needs[1].CurrentCount, Is.EqualTo(2));
        }

        [Test]
        public void The_content_reads_a_text_need_as_its_text()
        {
            var needs = MissionPage.Read(new PacketReader(Hex.Bytes(AcceptPageBytes))).Content.Needs;

            Assert.That(needs[2].Text, Is.EqualTo("Go"));
        }

        [Test]
        public void The_content_reads_the_prize_select_type_and_each_prize_with_its_two_values()
        {
            var content = MissionPage.Read(new PacketReader(Hex.Bytes(AcceptPageBytes))).Content;

            Assert.That(content.PrizeSelectType, Is.EqualTo(MissionContent.SelectOne));
            Assert.That(content.Prizes.Select(prize => prize.Type),
                Is.EqualTo(new[] { MissionPrize.Item, MissionPrize.Money }));
            Assert.That(content.Prizes[0].Value1, Is.EqualTo(3856));
            Assert.That(content.Prizes[0].Value2, Is.EqualTo(2));
            Assert.That(content.Prizes[1].Value1, Is.EqualTo(500));
        }

        [Test]
        public void A_mission_page_writes_the_fields_in_the_order_it_reads_them()
        {
            var page = MissionPage.Read(new PacketReader(Hex.Bytes(AcceptPageBytes)));
            var packet = new PacketWriter();

            page.Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(AcceptPageBytes)));
        }

        [TestCase(MissionPage.Delivery)]
        [TestCase(MissionPage.Pending)]
        public void A_delivery_and_a_pending_page_read_the_same_content(byte command)
        {
            var bytes = Hex.Bytes($"{command:X2}" + "0000002A" + HerbsName + ContentBytes);

            Assert.That(MissionPage.Read(new PacketReader(bytes)).Command, Is.EqualTo(command));
        }

        [Test]
        public void A_page_with_an_unknown_command_throws()
        {
            Assert.That(() => MissionPage.Read(new PacketReader(Hex.Bytes("09" + "0000002A" + HerbsName))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_page_with_an_unknown_need_type_throws()
        {
            var bytes = Hex.Bytes("06" + "0000002A" + HerbsName + "01" + "02" + "0001" + "0001" + "0001");

            Assert.That(() => MissionPage.Read(new PacketReader(bytes)), Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_mission_log_info_reads_the_id_the_name_and_the_content()
        {
            var packet = new PacketReader(Hex.Bytes("04D2" + HerbsName + ContentBytes));

            var info = MissionLogInfo.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(info.Id, Is.EqualTo(1234));
            Assert.That(info.Name, Is.EqualTo("Herbs"));
            Assert.That(info.Content.Needs, Has.Count.EqualTo(3));
            Assert.That(info.Content.Prizes, Has.Count.EqualTo(2));
        }

        [Test]
        public void A_mission_log_info_writes_the_fields_in_the_order_it_reads_them()
        {
            var bytes = Hex.Bytes("04D2" + HerbsName + ContentBytes);
            var packet = new PacketWriter();

            MissionLogInfo.Read(new PacketReader(bytes)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(bytes));
        }
    }
}
