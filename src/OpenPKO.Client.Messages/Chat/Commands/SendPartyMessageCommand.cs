using System;

namespace OpenPKO.Client.Messages.Chat.Commands
{
    public class SendPartyMessageCommand : IServerCommand
    {
        public SendPartyMessageCommand(string text)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string Text { get; }
    }
}
