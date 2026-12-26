using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    internal static class CharacterTradeSubCommand
    {
        public static void Expect(PacketReader packet, ushort expected, string noticeName)
        {
            var subCommand = packet.ReadUShort();

            if (subCommand != expected)
            {
                throw new InvalidDataException(
                    $"A {noticeName} carries sub-command {expected}, and this one carries {subCommand}.");
            }
        }
    }
}
