using Top.Client.Messages;
using Top.Client.Messages.Craft.Events;
using Top.Legacy.Protocol.Messages.LifeSkill;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Craft
{
    public static class CraftOpenDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            return CraftSkillMapper.ToSkill(BeginLifeSkillNotice.Read(packet).Type) is { } skill
                ? new CraftWindowOpenedEvent(skill)
                : null;
        }
    }
}
