using System;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class LifeSkillItemRequestTests
    {
        private const string NpcIdBytes = "00000123";

        private const string AcceptedManufacturingStartBytes = "00000000" + "B00019A7" + "000F" + "0016" + "0010"
                                                               + "0011" + "0019" + "001A";

        [Test]
        public void A_manufacturing_start_that_the_testing_server_accepted_writes_the_npc_id_as_unsigned()
        {
            var packet = new PacketWriter();

            new LifeSkillItemRequest(0, 2_952_796_583, [15, 22, 16, 17, 25, 26], null).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(AcceptedManufacturingStartBytes)));
        }

        [Test]
        public void A_manufacturing_request_is_the_type_the_npc_and_six_bag_slots()
        {
            var packet = new PacketWriter();

            new LifeSkillItemRequest(0, 0x123, [0, 4, 2, -1, 7, 31], null).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000000" + NpcIdBytes + "0000" + "0004" + "0002"
                                                               + "FFFF" + "0007" + "001F")));
        }

        [Test]
        public void An_analyze_request_has_four_bag_slots_and_no_answer()
        {
            var packet = new PacketWriter();

            new LifeSkillItemRequest(1, 0x123, [0, 1, 2, 3], null).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00000001" + NpcIdBytes + "0000" + "0001" + "0002"
                                                               + "0003")));
        }

        [TestCase(2, (short)1, "0001")]
        [TestCase(3, (short)75, "004B")]
        public void A_crafting_or_cooking_request_ends_with_the_answer(int type, short answer, string answerBytes)
        {
            var packet = new PacketWriter();

            new LifeSkillItemRequest(type, 0x123, [0, 1, 2, 3, 4, 5], answer).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes($"0000000{type}" + NpcIdBytes + "0000" + "0001"
                                                               + "0002" + "0003" + "0004" + "0005" + answerBytes)));
        }

        [TestCase(0, 6, false)]
        [TestCase(1, 4, false)]
        [TestCase(2, 6, true)]
        [TestCase(3, 6, true)]
        public void A_request_reads_what_it_writes(int type, int slotCount, bool hasAnswer)
        {
            var packet = new PacketWriter();
            var bagSlots = new short[slotCount];

            Array.Fill(bagSlots, (short)-1);
            bagSlots[0] = 9;
            new LifeSkillItemRequest(type, 77, bagSlots, hasAnswer ? (short)1 : null).Write(packet);

            var request = LifeSkillItemRequest.Read(new PacketReader(packet.ToArray()));

            Assert.That(request.Type, Is.EqualTo(type));
            Assert.That(request.NpcId, Is.EqualTo(77));
            Assert.That(request.BagSlots, Is.EqualTo(bagSlots));
            Assert.That(request.Answer, Is.EqualTo(hasAnswer ? (short)1 : null));
        }

        [TestCase(0, 4, null)]
        [TestCase(1, 6, null)]
        [TestCase(0, 6, (short)1)]
        [TestCase(2, 6, null)]
        [TestCase(4, 6, null)]
        public void A_request_that_does_not_fit_the_layout_of_its_type_throws(int type, int slotCount, short? answer)
        {
            Assert.That(() => new LifeSkillItemRequest(type, 0, new short[slotCount], answer),
                Throws.ArgumentException);
        }
    }
}
