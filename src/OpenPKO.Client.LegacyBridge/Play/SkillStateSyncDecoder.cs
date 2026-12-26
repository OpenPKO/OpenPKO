using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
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
