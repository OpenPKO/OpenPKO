using System;

namespace OpenPKO.Client.Messages.Chat.Commands
{
    public class SendLocalMessageCommand : IServerCommand
    {
        public SendLocalMessageCommand(string text)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string Text { get; }
    }
}
