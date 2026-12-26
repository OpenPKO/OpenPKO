using System;

namespace OpenPKO.Client.Messages.Chat.Commands
{
    public class SendWorldMessageCommand : IServerCommand
    {
        public SendWorldMessageCommand(string text)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string Text { get; }
    }
}
