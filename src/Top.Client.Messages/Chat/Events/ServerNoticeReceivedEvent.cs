using System;

namespace Top.Client.Messages.Chat.Events
{
    public class ServerNoticeReceivedEvent : IServerEvent
    {
        public ServerNoticeReceivedEvent(string text)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string Text { get; }
    }
}
