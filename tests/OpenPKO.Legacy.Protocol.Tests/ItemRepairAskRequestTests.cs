using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemRepairAskRequestTests
    {
        [Test]
        public void A_repair_ask_for_a_bag_item_is_the_world_id_the_handle_place_type_two_and_the_bag_slot()
        {
            var packet = new PacketWriter();

            new ItemRepairAskRequest(0xB00028CA, 67108867, ItemRepairAskRequest.BagPlace, 5).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("B00028CA" + "04000003" + "02" + "05")));
        }

        [Test]
        public void A_repair_ask_for_an_equipped_item_is_place_type_one_and_the_link_id()
        {
            var packet = new PacketWriter();

            new ItemRepairAskRequest(0xB00028CA, 67108867, ItemRepairAskRequest.EquipmentPlace, 9).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("B00028CA" + "04000003" + "01" + "09")));
        }

        [Test]
        public void A_repair_ask_reads_back_what_it_writes()
        {
            var ask = ItemRepairAskRequest.Read(
                new PacketReader(Hex.Bytes("B00028CA" + "04000003" + "01" + "09")));

            Assert.That(ask.WorldId, Is.EqualTo(0xB00028CA));
            Assert.That(ask.Handle, Is.EqualTo(67108867));
            Assert.That(ask.PlaceType, Is.EqualTo(ItemRepairAskRequest.EquipmentPlace));
            Assert.That(ask.PlaceId, Is.EqualTo(9));
        }

        [Test]
        public void A_repair_ask_with_a_short_body_throws()
        {
            Assert.That(() => ItemRepairAskRequest.Read(new PacketReader(Hex.Bytes("B00028CA" + "04000003" + "01"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
