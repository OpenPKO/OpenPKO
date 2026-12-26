using System;
using OpenPKO.Client.Messages;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class SkillBagSyncDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var sync = SkillBagSync.Read(packet);

            return SkillBagMapper.ToSkillBagChangedEvent(sync.WorldId, sync.SyncType, sync.DefaultSkillId,
                sync.Skills);
        }
    }
}
