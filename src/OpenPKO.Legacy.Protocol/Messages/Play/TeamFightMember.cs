using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class TeamFightMember
    {
        public TeamFightMember(string name, byte level, string jobName, ushort fightCount, ushort victoryCount)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Level = level;
            JobName = jobName ?? throw new ArgumentNullException(nameof(jobName));
            FightCount = fightCount;
            VictoryCount = victoryCount;
        }

        public string Name { get; }

        public byte Level { get; }

        public string JobName { get; }

        public ushort FightCount { get; }

        public ushort VictoryCount { get; }

        public static TeamFightMember Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var name = packet.ReadString();
            var level = packet.ReadByte();
            var jobName = packet.ReadString();
            var fightCount = packet.ReadUShort();

            return new TeamFightMember(name, level, jobName, fightCount, packet.ReadUShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Name);
            packet.WriteByte(Level);
            packet.WriteString(JobName);
            packet.WriteUShort(FightCount);
            packet.WriteUShort(VictoryCount);
        }
    }
}
