using System;
using Top.Client.Messages;
using Top.Client.Messages.Quests.Data;
using Top.Client.Messages.Quests.Events;
using Top.Legacy.Protocol.Messages.Mission;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Quests
{
    public static class TriggerActionDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var action = TriggerAction.Read(packet);
            QuestObjectiveKind? kind = action.Type switch
            {
                TriggerAction.Kill => QuestObjectiveKind.Kill,
                TriggerAction.GetItem => QuestObjectiveKind.Item,
                _ => null
            };

            return kind is { } objectiveKind
                ? new QuestProgressChangedEvent(objectiveKind, action.Id, action.Count, action.CurrentCount)
                : null;
        }
    }
}
