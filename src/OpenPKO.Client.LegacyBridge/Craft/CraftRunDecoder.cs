using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Craft
{
    public static class CraftRunDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            var notice = LifeSkillAnswerNotice.Read(packet);

            if (CraftSkillMapper.ToSkill(notice.Type) is not { } skill)
            {
                return null;
            }

            return notice.RunTime > 0
                ? new CraftRunStartedEvent(skill, TimeSpan.FromSeconds(notice.RunTime), notice.Text)
                : new CraftRunRejectedEvent(skill);
        }
    }
}
