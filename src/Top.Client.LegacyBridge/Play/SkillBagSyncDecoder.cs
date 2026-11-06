using System;
using Top.Client.Messages;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
