using System;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Messages.Play.Events
{
    public class ReviveOfferedEvent : IServerEvent
    {
        public ReviveOfferedEvent(uint worldId, string text, RespawnChoice choice)
        {
            WorldId = worldId;
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Choice = choice;
        }

        public uint WorldId { get; }

        public string Text { get; }

        public RespawnChoice Choice { get; }
    }
}
