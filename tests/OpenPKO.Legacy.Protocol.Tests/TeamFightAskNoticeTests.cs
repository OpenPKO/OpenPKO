using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class TeamFightAskNoticeTests
    {
        private static readonly string AnnHex = MemberHex("Ann", 45, "Champion", 30, 12);

        private static readonly string BoHex = MemberHex("Bo", 32, "Herbalist", 8, 3);

        [Test]
        public void A_team_fight_ask_reads_the_side_counts_from_the_last_two_bytes()
        {
            var packet = new PacketReader(Hex.Bytes(AnnHex + BoHex + "01" + "01"));

            var notice = TeamFightAskNotice.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(notice.SideOne.Select(member => member.Name), Is.EqualTo(new[] { "Ann" }));
            Assert.That(notice.SideTwo.Select(member => member.Name), Is.EqualTo(new[] { "Bo" }));

            var ann = notice.SideOne[0];
            Assert.That(ann.Level, Is.EqualTo(45));
            Assert.That(ann.JobName, Is.EqualTo("Champion"));
            Assert.That(ann.FightCount, Is.EqualTo(30));
            Assert.That(ann.VictoryCount, Is.EqualTo(12));
        }

        [Test]
        public void A_team_fight_ask_splits_the_members_into_the_sides_by_the_counts()
        {
            var members = new[] { "A1", "A2", "A3", "B1", "B2" }.Select(name => MemberHex(name, 1, "Newbie", 0, 0));

            var notice = TeamFightAskNotice.Read(new PacketReader(Hex.Bytes(string.Concat(members) + "03" + "02")));

            Assert.That(notice.SideOne.Select(member => member.Name), Is.EqualTo(new[] { "A1", "A2", "A3" }));
            Assert.That(notice.SideTwo.Select(member => member.Name), Is.EqualTo(new[] { "B1", "B2" }));
        }

        [Test]
        public void A_team_fight_ask_writes_the_members_then_the_two_counts()
        {
            var packet = new PacketWriter();

            new TeamFightAskNotice(
                [new TeamFightMember("Ann", 45, "Champion", 30, 12)],
                [new TeamFightMember("Bo", 32, "Herbalist", 8, 3)]).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(AnnHex + BoHex + "01" + "01")));
        }

        [Test]
        public void A_team_fight_ask_with_counts_for_more_members_than_it_holds_throws()
        {
            Assert.That(() => TeamFightAskNotice.Read(new PacketReader(Hex.Bytes(AnnHex + "01" + "01"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void A_team_fight_ask_with_no_counts_throws()
        {
            Assert.That(() => TeamFightAskNotice.Read(new PacketReader(Hex.Bytes("01"))),
                Throws.InstanceOf<InvalidDataException>());
        }

        private static string MemberHex(string name, byte level, string jobName, ushort fights, ushort victories)
        {
            return StringHex(name) + level.ToString("X2") + StringHex(jobName) + fights.ToString("X4") +
                   victories.ToString("X4");
        }

        private static string StringHex(string text)
        {
            return (text.Length + 1).ToString("X4") + Convert.ToHexString(Encoding.ASCII.GetBytes(text)) + "00";
        }
    }
}
