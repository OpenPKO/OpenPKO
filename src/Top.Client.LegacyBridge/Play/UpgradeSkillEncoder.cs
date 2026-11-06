using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
