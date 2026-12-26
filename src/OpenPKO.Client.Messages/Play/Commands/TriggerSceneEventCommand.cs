namespace OpenPKO.Client.Messages.Play.Commands
{
    public class TriggerSceneEventCommand : IServerCommand
    {
        public TriggerSceneEventCommand(uint worldId, uint targetId, int targetHandle, int sceneEventId)
        {
            WorldId = worldId;
            TargetId = targetId;
            TargetHandle = targetHandle;
            SceneEventId = sceneEventId;
        }

        public uint WorldId { get; }

        public uint TargetId { get; }

        public int TargetHandle { get; }

        public int SceneEventId { get; }
    }
}
