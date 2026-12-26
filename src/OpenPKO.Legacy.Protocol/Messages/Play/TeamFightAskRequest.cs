using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class TeamFightAskRequest
    {
        public TeamFightAskRequest(byte type, uint targetWorldId, uint targetHandle)
        {
            Type = type;
            TargetWorldId = targetWorldId;
            TargetHandle = targetHandle;
        }

        public byte Type { get; }

        public uint TargetWorldId { get; }

        public uint TargetHandle { get; }

        public static TeamFightAskRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new TeamFightAskRequest(packet.ReadByte(), packet.ReadUInt(), packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);
            packet.WriteUInt(TargetWorldId);
            packet.WriteUInt(TargetHandle);
        }
    }
}
