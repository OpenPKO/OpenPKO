using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public static class GuildMemberSubType
    {
        public const byte Start = 1;
        public const byte Add = 2;
        public const byte Delete = 3;
        public const byte Online = 4;
        public const byte Offline = 5;
        public const byte Stop = 6;

        internal static void Expect(PacketReader packet, byte expected, string packetName)
        {
            var subType = packet.ReadByte();

            if (subType != expected)
            {
                throw new InvalidDataException(
                    $"A {packetName} carries sub-type {expected}, and this one carries {subType}.");
            }
        }

        internal static byte ExpectOneOf(PacketReader packet, byte[] expected, string packetName)
        {
            var subType = packet.ReadByte();

            if (Array.IndexOf(expected, subType) < 0)
            {
                throw new InvalidDataException(
                    $"A {packetName} carries one of the sub-types {string.Join(", ", expected)}, and this one carries {subType}.");
            }

            return subType;
        }
    }
}
