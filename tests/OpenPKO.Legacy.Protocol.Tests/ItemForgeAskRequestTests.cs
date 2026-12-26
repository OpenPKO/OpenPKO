using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class ItemForgeAskRequestTests
    {
        private const string ThreeCellAsk = "01" + "01" + "0001" + "0004" + "0001" + "0001" + "0007" + "0001" + "0001"
                                            + "000A" + "0001" + "0000" + "0000";

        [Test]
        public void A_forge_ask_is_sure_the_type_and_five_groups_of_bag_cells()
        {
            var packet = new PacketWriter();

            new ItemForgeAskRequest(1,
            [
                new ItemForgeGroup([new ItemForgeCell(4, 1)]),
                new ItemForgeGroup([new ItemForgeCell(7, 1)]),
                new ItemForgeGroup([new ItemForgeCell(10, 1)]),
            ]).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(ThreeCellAsk)));
        }

        [Test]
        public void A_forge_ask_with_no_groups_writes_five_empty_groups()
        {
            var packet = new PacketWriter();

            new ItemForgeAskRequest(9, []).Write(packet);

            Assert.That(packet.ToArray(),
                Is.EqualTo(Hex.Bytes("01" + "09" + "0000" + "0000" + "0000" + "0000" + "0000")));
        }

        [Test]
        public void A_forge_cancel_is_one_byte_zero()
        {
            var packet = new PacketWriter();

            ItemForgeAskRequest.Cancel().Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("00")));
        }

        [Test]
        public void A_forge_ask_reads_back_what_it_writes()
        {
            var ask = ItemForgeAskRequest.Read(new PacketReader(Hex.Bytes(ThreeCellAsk)));

            Assert.That(ask.IsSure, Is.True);
            Assert.That(ask.Type, Is.EqualTo(1));
            Assert.That(ask.Groups.Select(group => group.Cells.Count), Is.EqualTo(new[] { 1, 1, 1, 0, 0 }));
            Assert.That(ask.Groups[2].Cells.Single(), Is.EqualTo(new ItemForgeCell(10, 1)));
        }

        [Test]
        public void A_forge_cancel_reads_as_not_sure_with_no_groups()
        {
            var ask = ItemForgeAskRequest.Read(new PacketReader(Hex.Bytes("00")));

            Assert.That(ask.IsSure, Is.False);
            Assert.That(ask.Groups, Is.Empty);
        }

        [Test]
        public void A_forge_ask_with_more_than_five_groups_throws()
        {
            Assert.That(() => new ItemForgeAskRequest(1, Enumerable.Repeat(new ItemForgeGroup([]), 6).ToArray()),
                Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void A_forge_ask_with_a_short_group_throws()
        {
            Assert.That(() => ItemForgeAskRequest.Read(new PacketReader(Hex.Bytes("01" + "01" + "0001" + "0004"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
