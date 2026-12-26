using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.LegacyBridge.Quests
{
    public static class NpcQuestMarkMapper
    {
        private const byte Accept = 1 << 0;
        private const byte Delivery = 1 << 1;
        private const byte Pending = 1 << 2;

        public static NpcQuestMark ToQuestMark(byte npcState)
        {
            if ((npcState & Delivery) != 0)
            {
                return NpcQuestMark.Ready;
            }

            if ((npcState & Accept) != 0)
            {
                return NpcQuestMark.New;
            }

            return (npcState & Pending) != 0 ? NpcQuestMark.InProgress : NpcQuestMark.None;
        }
    }
}
