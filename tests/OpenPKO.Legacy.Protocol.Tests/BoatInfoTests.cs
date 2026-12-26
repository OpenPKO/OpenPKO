using System;
using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class BoatInfoTests
    {
        private const string HeadBytes =
            "0000002A" + "0006" + "506561726C00" + "0007" + "47616C6C657900" + "0005" + "4661737400" + "0007" +
            "417267656E7400";

        private const string BodyBytes = "0003" + "00000010" + "0005" + "48756C6C00";

        private const string UpgradePartsBytes =
            "01" + "00000011" + "0004" + "426F7700" + "02" + "00000012" + "0004" + "456E6700" +
            "00000021" + "00000022" + "00000000" + "00000000";

        private const string CannonAndEquipmentBytes = "01" + "0004" + "47756E00" + "00" + "0005" + "4E6F6E6500";

        private const string StatsBytes =
            "00000064" + "0000000A" + "00000014" + "0000001E" + "00000028" + "00000032" + "0000003C" + "00000046" +
            "00000050" + "0000005A" + "00000005" + "000004B0" + "0020";

        private const string FixedBoatBytes =
            HeadBytes + "00" + BodyBytes + CannonAndEquipmentBytes + StatsBytes;

        private const string UpgradableBoatBytes =
            HeadBytes + "01" + BodyBytes + UpgradePartsBytes + CannonAndEquipmentBytes + StatsBytes;

        private const string CapturedHeadBytes =
            "B0002F8A000750726F62653600000A53776F7264666973680000023000000E417267656E74204861" +
            "72626F7200";

        private const string CapturedBodyBytes =
            "01019577733940001342696F2053776F7264666973682048756C6C00";

        private const string CapturedUpgradePartsBytes =
            "000000000000154C6967687420426174746C657368697020426F77000000000000000F42696F2054" +
            "6872617368203130300000000000000000000000000000000000";

        private const string CapturedCannonAndEquipmentBytes =
            "0000174F534D2050656E6574726174696E672043616E6E6F6E0000000C46697368696E67204E6574" +
            "00";

        private const string CapturedStatsBytes =
            "00007332000000CA0000012F000012FC000012FC000001C20000000000000058000004B0000004B0" +
            "00000001000000640018";

        private const string CapturedBoatBytes =
            CapturedHeadBytes + CapturedBodyBytes + CapturedUpgradePartsBytes + CapturedCannonAndEquipmentBytes +
            CapturedStatsBytes;

        private const string CapturedBuildHeadBytes =
            "00000000" + "000100" + "000A53776F7264666973680000023000000E417267656E7420486172626F7200";

        private const string CapturedBuildChangeUpgradePartsBytes =
            "0200000000000B47616C6C657920426F77" + "00" + "0100000000000F42696F20546872617368203131300000000000" +
            "000000000000000000000000";

        private const string CapturedBuildChangeCannonAndEquipmentBytes =
            "02000D4F534D204465766F75726572000100" + "0F4D656368616E6963616C2041726D00";

        private const string CapturedBuildChangeStatsBytes =
            "00007F78000000E300000155000012FC000012FC000001CC00000000000000580000053200000532000000010000006D" +
            "0018";

        private const string CapturedBuildStartBytes =
            CapturedBuildHeadBytes + CapturedBodyBytes + CapturedUpgradePartsBytes + CapturedCannonAndEquipmentBytes +
            CapturedStatsBytes;

        private const string CapturedBuildChangeBytes =
            CapturedBuildHeadBytes + CapturedBodyBytes + CapturedBuildChangeUpgradePartsBytes +
            CapturedBuildChangeCannonAndEquipmentBytes + CapturedBuildChangeStatsBytes;

        [Test]
        public void A_fixed_boat_reads_its_names_its_body_and_its_stats()
        {
            var packet = new PacketReader(Hex.Bytes(FixedBoatBytes));

            var info = BoatInfo.Read(packet);

            Assert.That(info.BoatId, Is.EqualTo(42));
            Assert.That(info.Name, Is.EqualTo("Pearl"));
            Assert.That(info.ShipName, Is.EqualTo("Galley"));
            Assert.That(info.Description, Is.EqualTo("Fast"));
            Assert.That(info.Berth, Is.EqualTo("Argent"));
            Assert.That(info.PositionId, Is.EqualTo(3));
            Assert.That(info.Body.Model, Is.EqualTo(0x10));
            Assert.That(info.Body.Name, Is.EqualTo("Hull"));
            Assert.That(info.IsUpgradable, Is.False);
            Assert.That(info.Header, Is.Null);
            Assert.That(info.Engine, Is.Null);
            Assert.That(info.Motors, Is.Null);
            Assert.That(info.Cannon.Flag, Is.EqualTo(1));
            Assert.That(info.Cannon.Name, Is.EqualTo("Gun"));
            Assert.That(info.Equipment.Flag, Is.Zero);
            Assert.That(info.Equipment.Name, Is.EqualTo("None"));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void The_stats_follow_the_order_of_the_original_client()
        {
            var stats = BoatInfo.Read(new PacketReader(Hex.Bytes(FixedBoatBytes))).Stats;

            Assert.That(stats.Money, Is.EqualTo(100));
            Assert.That(stats.MinAttack, Is.EqualTo(10));
            Assert.That(stats.MaxAttack, Is.EqualTo(20));
            Assert.That(stats.CurrentEndure, Is.EqualTo(30));
            Assert.That(stats.MaxEndure, Is.EqualTo(40));
            Assert.That(stats.Speed, Is.EqualTo(50));
            Assert.That(stats.Distance, Is.EqualTo(60));
            Assert.That(stats.Defence, Is.EqualTo(70));
            Assert.That(stats.CurrentSupply, Is.EqualTo(80));
            Assert.That(stats.MaxSupply, Is.EqualTo(90));
            Assert.That(stats.Consume, Is.EqualTo(5));
            Assert.That(stats.AttackTime, Is.EqualTo(1200));
            Assert.That(stats.Capacity, Is.EqualTo(32));
        }

        [Test]
        public void An_upgradable_boat_reads_its_header_its_engine_and_four_motors()
        {
            var packet = new PacketReader(Hex.Bytes(UpgradableBoatBytes));

            var info = BoatInfo.Read(packet);

            Assert.That(info.IsUpgradable, Is.True);
            Assert.That(info.Header.Flag, Is.EqualTo(1));
            Assert.That(info.Header.Model, Is.EqualTo(0x11));
            Assert.That(info.Header.Name, Is.EqualTo("Bow"));
            Assert.That(info.Engine.Flag, Is.EqualTo(2));
            Assert.That(info.Engine.Model, Is.EqualTo(0x12));
            Assert.That(info.Engine.Name, Is.EqualTo("Eng"));
            Assert.That(info.Motors, Is.EqualTo(new uint[] { 0x21, 0x22, 0, 0 }));
            Assert.That(info.Stats.Capacity, Is.EqualTo(32));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase(FixedBoatBytes)]
        [TestCase(UpgradableBoatBytes)]
        public void A_boat_writes_back_the_bytes_it_was_read_from(string hex)
        {
            var packet = new PacketWriter();

            BoatInfo.Read(new PacketReader(Hex.Bytes(hex))).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(hex)));
        }

        [Test]
        public void A_boat_that_ends_inside_its_stats_throws()
        {
            var cut = FixedBoatBytes.Substring(0, FixedBoatBytes.Length - 6);

            Assert.That(() => BoatInfo.Read(new PacketReader(Hex.Bytes(cut))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_boat_info_captured_from_the_server_reads_its_names_its_parts_and_its_stats()
        {
            var packet = new PacketReader(Hex.Bytes(CapturedBoatBytes));

            var info = BoatInfo.Read(packet);

            Assert.That(info.BoatId, Is.EqualTo(0xB0002F8A));
            Assert.That(info.Name, Is.EqualTo("Probe6"));
            Assert.That(info.ShipName, Is.EqualTo("Swordfish"));
            Assert.That(info.Description, Is.EqualTo("0"));
            Assert.That(info.Berth, Is.EqualTo("Argent Harbor"));
            Assert.That(info.IsUpgradable, Is.True);
            Assert.That(info.PositionId, Is.EqualTo(405));
            Assert.That(info.Body.Model, Is.EqualTo(2004040000));
            Assert.That(info.Body.Name, Is.EqualTo("Bio Swordfish Hull"));
            Assert.That(info.Header.Name, Is.EqualTo("Light Battleship Bow"));
            Assert.That(info.Engine.Name, Is.EqualTo("Bio Thrash 100"));
            Assert.That(info.Motors, Is.EqualTo(new uint[4]));
            Assert.That(info.Cannon.Name, Is.EqualTo("OSM Penetrating Cannon"));
            Assert.That(info.Equipment.Name, Is.EqualTo("Fishing Net"));
            Assert.That(info.Stats.Money, Is.EqualTo(29490));
            Assert.That(info.Stats.MinAttack, Is.EqualTo(202));
            Assert.That(info.Stats.MaxAttack, Is.EqualTo(303));
            Assert.That(info.Stats.CurrentEndure, Is.EqualTo(4860));
            Assert.That(info.Stats.MaxEndure, Is.EqualTo(4860));
            Assert.That(info.Stats.Speed, Is.EqualTo(450));
            Assert.That(info.Stats.Distance, Is.Zero);
            Assert.That(info.Stats.Defence, Is.EqualTo(88));
            Assert.That(info.Stats.CurrentSupply, Is.EqualTo(1200));
            Assert.That(info.Stats.MaxSupply, Is.EqualTo(1200));
            Assert.That(info.Stats.Consume, Is.EqualTo(1));
            Assert.That(info.Stats.AttackTime, Is.EqualTo(100));
            Assert.That(info.Stats.Capacity, Is.EqualTo(24));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_boat_build_start_captured_from_the_server_has_no_boat_id_no_boat_name_and_the_first_parts()
        {
            var packet = new PacketReader(Hex.Bytes(CapturedBuildStartBytes));

            var info = BoatInfo.Read(packet);

            Assert.That(info.BoatId, Is.Zero);
            Assert.That(info.Name, Is.Empty);
            Assert.That(info.ShipName, Is.EqualTo("Swordfish"));
            Assert.That(info.Berth, Is.EqualTo("Argent Harbor"), "the dock of the new boat");
            Assert.That(info.Header.Flag, Is.Zero);
            Assert.That(info.Header.Model, Is.Zero);
            Assert.That(info.Engine.Flag, Is.Zero);
            Assert.That(info.Cannon.Flag, Is.Zero);
            Assert.That(info.Equipment.Flag, Is.Zero);
            Assert.That(info.Stats.Money, Is.EqualTo(29490), "the sum of the part prices");
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_boat_build_change_captured_from_the_server_reads_the_wrapped_part_indexes()
        {
            var packet = new PacketReader(Hex.Bytes(CapturedBuildChangeBytes));

            var info = BoatInfo.Read(packet);

            Assert.That(info.Header.Flag, Is.EqualTo(2), "the request asked for header -1, the last of three");
            Assert.That(info.Header.Name, Is.EqualTo("Galley Bow"));
            Assert.That(info.Engine.Flag, Is.EqualTo(1));
            Assert.That(info.Engine.Name, Is.EqualTo("Bio Thrash 110"));
            Assert.That(info.Cannon.Flag, Is.EqualTo(2));
            Assert.That(info.Cannon.Name, Is.EqualTo("OSM Devourer"));
            Assert.That(info.Equipment.Flag, Is.EqualTo(1));
            Assert.That(info.Equipment.Name, Is.EqualTo("Mechanical Arm"));
            Assert.That(info.Stats.Money, Is.EqualTo(32632));
            Assert.That(info.Stats.MinAttack, Is.EqualTo(227));
            Assert.That(info.Stats.MaxAttack, Is.EqualTo(341));
            Assert.That(info.Stats.Speed, Is.EqualTo(460));
            Assert.That(info.Stats.MaxSupply, Is.EqualTo(1330));
            Assert.That(info.Stats.AttackTime, Is.EqualTo(109));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [TestCase(CapturedBuildStartBytes)]
        [TestCase(CapturedBuildChangeBytes)]
        public void A_boat_build_captured_from_the_server_writes_the_same_bytes(string hex)
        {
            var packet = new PacketWriter();

            BoatInfo.Read(new PacketReader(Hex.Bytes(hex))).Write(packet);

            Assert.That(Convert.ToHexString(packet.ToArray()), Is.EqualTo(hex));
        }

        [Test]
        public void A_boat_info_captured_from_the_server_writes_the_same_bytes()
        {
            var info = BoatInfo.Read(new PacketReader(Hex.Bytes(CapturedBoatBytes)));
            var packet = new PacketWriter();

            info.Write(packet);

            Assert.That(Convert.ToHexString(packet.ToArray()), Is.EqualTo(CapturedBoatBytes));
        }
    }
}
