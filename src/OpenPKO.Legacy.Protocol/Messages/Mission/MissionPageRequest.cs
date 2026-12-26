using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionPageRequest
    {
        public MissionPageRequest(uint npcId, byte command, byte selectedPrize, byte parameter)
        {
            NpcId = npcId;
            Command = command;
            SelectedPrize = selectedPrize;
            Parameter = parameter;
        }

        public uint NpcId { get; }

        public byte Command { get; }

        public byte SelectedPrize { get; }

        public byte Parameter { get; }

        public static MissionPageRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var subCommand = packet.ReadUShort();

            if (subCommand != MissionSelectRequest.SubCommand)
            {
                throw new InvalidDataException(
                    $"A mission page request carries sub-command {MissionSelectRequest.SubCommand}, and this one " +
                    $"carries {subCommand}.");
            }

            var command = packet.ReadByte();
            var selectedPrize = packet.ReadByte();

            return new MissionPageRequest(npcId, command, selectedPrize, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteUShort(MissionSelectRequest.SubCommand);
            packet.WriteByte(Command);
            packet.WriteByte(SelectedPrize);
            packet.WriteByte(Parameter);
        }
    }
}
