using System;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Legacy.Protocol.Messages.Characters;

namespace OpenPKO.Client.LegacyBridge.Play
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
