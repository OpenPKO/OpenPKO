using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Quests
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
