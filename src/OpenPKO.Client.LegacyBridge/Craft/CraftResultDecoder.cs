using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Craft
{
    public static class CraftResultDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            var notice = LifeSkillAskNotice.Read(packet);

            return CraftSkillMapper.ToSkill(notice.Type) is { } skill
                ? new CraftFinishedEvent(skill, notice.Result >= 0 ? notice.Result : null, notice.Text)
                : null;
        }
    }
}
