using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class FunctionPageTests
    {
        private const string Head = "0000002A" + "03" + "0006" + "416E6E653A" + "00";

        private const string Options = "02" + "0004" + "427579" + "00" + "0005" + "5365656B" + "00";

        private const string Quests = "01" + "0004" + "4F6E65" + "00" + "02";

        private const string FullPageBytes = Head + Options + Quests;

        private const string PageWithNoQuestCountBytes = Head + Options;

        [Test]
        public void A_function_page_reads_the_npc_id_the_page_the_text_the_options_and_the_quests()
        {
            var packet = new PacketReader(Hex.Bytes(FullPageBytes));

            var page = FunctionPage.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(page.NpcId, Is.EqualTo(42u));
            Assert.That(page.Page, Is.EqualTo(3));
            Assert.That(page.Text, Is.EqualTo("Anne:"));
            Assert.That(page.Options, Is.EqualTo(new[] { "Buy", "Seek" }));
            Assert.That(page.Quests.Select(quest => quest.Title), Is.EqualTo(new[] { "One" }));
            Assert.That(page.Quests.Select(quest => quest.State), Is.EqualTo(new byte[] { 2 }));
        }

        [Test]
        public void A_function_page_writes_its_fields_in_the_order_it_reads_them()
        {
            var packet = new PacketWriter();
            new FunctionPage(42, 3, "Anne:", ["Buy", "Seek"], [new FunctionPageQuest("One", 2)]).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(FullPageBytes)));
        }

        [Test]
        public void A_function_page_that_ends_after_the_options_has_no_quests()
        {
            var packet = new PacketReader(Hex.Bytes(PageWithNoQuestCountBytes));

            var page = FunctionPage.Read(packet);

            Assert.That(page.Options, Is.EqualTo(new[] { "Buy", "Seek" }));
            Assert.That(page.Quests, Is.Empty);
        }

        [Test]
        public void A_function_page_cut_inside_an_option_throws()
        {
            Assert.That(
                () => FunctionPage.Read(new PacketReader(Hex.Bytes(Head + "02" + "0004" + "427579" + "00"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_function_page_with_no_bytes_throws()
        {
            Assert.That(
                () => FunctionPage.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
