using System;
using Top.Client.Messages;
using Top.Client.Messages.Play.Events;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
{
    public static class SkillStateSyncDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = SkillStateNotice.Read(packet);

            return new SkillStatesChangedEvent(notice.WorldId,
                SkillStateMapper.ToSkillStates(notice.ServerTime, notice.States));
        }
    }
}
