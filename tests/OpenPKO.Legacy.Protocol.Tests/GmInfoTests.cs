using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Friends;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GmInfoTests
    {
        private const string Gm1 = "00000007" + "0004" + "474D3100" + "000100" + "0002";

        private const string Gm2 = "00000009" + "0004" + "474D3200" + "000100" + "0003";

        private const string StartBytes = "01" + "02" + Gm1 + "01" + Gm2 + "00";

        private const string AddBytes = "02" + "0003" + "474D00" + Gm1;

        [Test]
        public void A_start_reads_each_gm_and_its_online_state()
        {
            var packet = new PacketReader(Hex.Bytes(StartBytes));

            var info = GmInfo.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(info.Kind, Is.EqualTo(GmInfo.Start));
            Assert.That(info.Entries.Select(entry => entry.Member.CharacterId), Is.EqualTo(new uint[] { 7, 9 }));
            Assert.That(info.Entries.Select(entry => entry.Member.Name), Is.EqualTo(new[] { "GM1", "GM2" }));
            Assert.That(info.Entries.Select(entry => entry.Member.Icon), Is.EqualTo(new ushort[] { 2, 3 }));
            Assert.That(info.Entries.Select(entry => entry.IsOnline), Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void An_add_reads_the_group_and_then_the_gm()
        {
            var packet = new PacketReader(Hex.Bytes(AddBytes));

            var info = GmInfo.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(info.Kind, Is.EqualTo(GmInfo.Add));
            Assert.That(info.Group, Is.EqualTo("GM"));
            Assert.That(info.Member.CharacterId, Is.EqualTo(7u));
            Assert.That(info.Member.Name, Is.EqualTo("GM1"));
            Assert.That(info.CharacterId, Is.EqualTo(7u));
        }

        [TestCase(GmInfo.Delete)]
        [TestCase(GmInfo.Online)]
        [TestCase(GmInfo.Offline)]
        public void A_change_reads_the_character_id(byte kind)
        {
            var packet = new PacketReader(Hex.Bytes(kind.ToString("X2") + "00000007"));

            var info = GmInfo.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(info.Kind, Is.EqualTo(kind));
            Assert.That(info.CharacterId, Is.EqualTo(7u));
        }

        [Test]
        public void A_start_writes_the_bytes_it_reads()
        {
            var packet = new PacketWriter();
            GmInfo.Started(
            [
                new GmInfoEntry(new GmInfoMember(7, "GM1", string.Empty, 2), 1),
                new GmInfoEntry(new GmInfoMember(9, "GM2", string.Empty, 3), 0),
            ]).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(StartBytes)));
        }

        [Test]
        public void An_add_writes_the_bytes_it_reads()
        {
            var packet = new PacketWriter();
            GmInfo.Added("GM", new GmInfoMember(7, "GM1", string.Empty, 2)).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(AddBytes)));
        }

        [Test]
        public void A_delete_writes_the_kind_then_the_id()
        {
            var packet = new PacketWriter();
            GmInfo.Changed(GmInfo.Delete, 7).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes("03" + "00000007")));
        }

        [Test]
        public void A_change_of_another_kind_is_refused()
        {
            Assert.That(() => GmInfo.Changed(GmInfo.Add, 7), Throws.ArgumentException);
        }

        [Test]
        public void An_unknown_kind_throws()
        {
            Assert.That(() => GmInfo.Read(new PacketReader(Hex.Bytes("06" + "00000007"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_gm_info_with_no_bytes_throws()
        {
            Assert.That(() => GmInfo.Read(new PacketReader(Array.Empty<byte>())),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
