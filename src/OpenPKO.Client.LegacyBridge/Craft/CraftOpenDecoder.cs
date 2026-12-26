using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Craft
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
