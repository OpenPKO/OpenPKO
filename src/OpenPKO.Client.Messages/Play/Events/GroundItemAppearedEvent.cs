using System.Numerics;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class GroundItemAppearedEvent : IServerEvent
    {
        public GroundItemAppearedEvent(uint worldId, int handle, int itemId, Vector2 position, int angle, int count,
            GroundItemAppearType appearType, uint sourceId, SceneEvent? sceneEvent)
        {
            WorldId = worldId;
            Handle = handle;
            ItemId = itemId;
            Position = position;
            Angle = angle;
            Count = count;
            AppearType = appearType;
            SourceId = sourceId;
            SceneEvent = sceneEvent;
        }

        public uint WorldId { get; }

        public int Handle { get; }

        public int ItemId { get; }

        public Vector2 Position { get; }

        public int Angle { get; }

        public int Count { get; }

        public GroundItemAppearType AppearType { get; }

        public uint SourceId { get; }

        public SceneEvent? SceneEvent { get; }
    }
}
