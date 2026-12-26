using System;

namespace OpenPKO.Client.Messages.Chat.Commands
{
    public class SendTradeMessageCommand : IServerCommand
    {
        public SendTradeMessageCommand(string text)
        {
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string Text { get; }
    }
}
