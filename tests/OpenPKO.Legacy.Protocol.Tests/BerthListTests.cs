using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BerthListTests
    {
        private const string PinnedLaunchListHex =
            "B000291E" + "01" + "01" + "0016" + "50726F62653620205B5374617475731A476F6F645D00";

        [Test]
        public void A_launch_list_reads_the_npc_the_list_type_and_the_boat_names()
        {
            var packet = new PacketReader(Hex.Bytes("0000002A" + "01" + "02" + "0004" + "4F6E6500" + "0004" +
                                                    "54776F00"));

            var list = BerthList.Read(packet);

            Assert.That(list.NpcId, Is.EqualTo(42));
            Assert.That(list.ListType, Is.EqualTo(BerthList.LaunchList));
            Assert.That(list.BoatNames, Is.EqualTo(new[] { "One", "Two" }));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_launch_list_of_one_boat_names_the_boat_and_its_state()
        {
            var packet = new PacketReader(Hex.Bytes(PinnedLaunchListHex));

            var list = BerthList.Read(packet);

            Assert.That(list.NpcId, Is.EqualTo(0xB000291E));
            Assert.That(list.ListType, Is.EqualTo(BerthList.LaunchList));
            Assert.That(list.BoatNames, Has.Count.EqualTo(1));
            Assert.That(list.BoatNames[0], Does.Contain("  [Status").And.EndWith("Good]"));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_pinned_launch_list_writes_back_the_bytes_the_server_sent()
        {
            var packet = new PacketWriter();

            BerthList.Read(new PacketReader(Hex.Bytes(PinnedLaunchListHex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(PinnedLaunchListHex)));
        }

        [Test]
        public void A_list_with_no_boats_reads_no_names()
        {
            var packet = new PacketReader(Hex.Bytes("00000000" + "02" + "00"));

            var list = BerthList.Read(packet);

            Assert.That(list.ListType, Is.EqualTo(2));
            Assert.That(list.BoatNames, Is.Empty);
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_launch_list_writes_the_npc_the_type_the_count_then_each_name_as_a_string()
        {
            var packet = new PacketWriter();

            new BerthList(42, BerthList.LaunchList, new[] { "One", "Two" }).Write(packet);

            Assert.That(packet.ToArray(),
                Is.EqualTo(Hex.Bytes("0000002A" + "01" + "02" + "0004" + "4F6E6500" + "0004" + "54776F00")));
        }

        [Test]
        public void A_list_that_runs_out_of_names_throws()
        {
            Assert.That(
                () => BerthList.Read(new PacketReader(Hex.Bytes("0000002A" + "01" + "02" + "0004" + "4F6E6500"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
