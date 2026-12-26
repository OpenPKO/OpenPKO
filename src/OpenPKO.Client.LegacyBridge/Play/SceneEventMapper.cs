using System;
using Top.Client.Messages.Play.Data;
using Top.Legacy.Protocol.Messages.Characters;

namespace Top.Client.LegacyBridge.Play
{
    public static class SceneEventMapper
    {
        private const int EventRecordIdMask = 0x0FFF;

        public static SceneEvent? ToSceneEvent(EntityEvent entityEvent)
        {
            if (entityEvent == null)
            {
                throw new ArgumentNullException(nameof(entityEvent));
            }

            var sceneEventId = entityEvent.EventId & EventRecordIdMask;

            return sceneEventId == 0 ? null : new SceneEvent(sceneEventId, entityEvent.EventName);
        }
    }
}
