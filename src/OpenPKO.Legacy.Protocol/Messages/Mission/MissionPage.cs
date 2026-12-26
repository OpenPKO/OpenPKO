using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionPage
    {
        public const byte Accept = 6;
        public const byte Delivery = 7;
        public const byte Pending = 8;

        public MissionPage(byte command, uint npcId, string name, MissionContent content)
        {
            Command = command;
            NpcId = npcId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public byte Command { get; }

        public uint NpcId { get; }

        public string Name { get; }

        public MissionContent Content { get; }

        public static MissionPage Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var command = packet.ReadByte();
            var npcId = packet.ReadUInt();
            var name = packet.ReadString();

            if (command != Accept && command != Delivery && command != Pending)
            {
                throw new InvalidDataException(
                    $"A mission page has the command accept, delivery or pending, and this one has {command}.");
            }

            return new MissionPage(command, npcId, name, MissionContent.Read(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Command);
            packet.WriteUInt(NpcId);
            packet.WriteString(Name);
            Content.Write(packet);
        }
    }
}
