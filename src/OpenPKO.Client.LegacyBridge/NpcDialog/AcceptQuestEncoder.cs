using System;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcDialog
{
    public static class AcceptQuestEncoder
    {
        private const byte NoReward = 0;

        private const byte NoParameter = 0;

        public static void Encode(AcceptQuestCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new MissionPageRequest(command.NpcId, MissionPage.Accept, NoReward, NoParameter).Write(packet);
        }
    }
}
