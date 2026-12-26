using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class UpgradeSkillEncoder
    {
        private const byte OneLevel = 1;

        public static void Encode(UpgradeSkillCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new SkillUpgradeRequest((short)command.SkillId, OneLevel).Write(packet);
        }
    }
}
