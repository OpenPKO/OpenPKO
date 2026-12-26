using System;
using System.Linq;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class CastSkillEncoder
    {
        private const byte NoFight = 0;

        public static void Encode(CastSkillCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var path = command.Path.Select(MapPointMapper.ToPacketPoint).ToArray();

            new SkillRequest(command.WorldId, packetId, SkillRequest.WalkThenCast, NoFight, path, command.SkillId,
                command.TargetId, command.TargetHandle).Write(packet);
        }

        public static void Encode(CastSkillOnGroundCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var path = command.Path.Select(MapPointMapper.ToPacketPoint).ToArray();

            new SkillRequest(command.WorldId, packetId, SkillRequest.WalkThenCast, NoFight, path, command.SkillId,
                MapPointMapper.ToPacketPoint(command.GroundPoint)).Write(packet);
        }
    }
}
