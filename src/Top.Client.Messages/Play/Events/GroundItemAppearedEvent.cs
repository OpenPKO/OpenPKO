using System.Numerics;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Messages.Play.Events
{
    public class GroundItemAppearedEvent : IServerEvent
    {
        public GroundItemAppearedEvent(uint worldId, int handle, int itemId, Vector2 position, SceneEvent? sceneEvent)
        {
            WorldId = worldId;
            Handle = handle;
            ItemId = itemId;
            Position = position;
            SceneEvent = sceneEvent;
        }

        public uint WorldId { get; }

        public int Handle { get; }

        public int ItemId { get; }

        public Vector2 Position { get; }

        public SceneEvent? SceneEvent { get; }
    }
}
