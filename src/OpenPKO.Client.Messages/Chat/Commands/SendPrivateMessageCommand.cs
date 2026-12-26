using System;

namespace OpenPKO.Client.Messages.Chat.Commands
{
    public class SendPrivateMessageCommand : IServerCommand
    {
        public SendPrivateMessageCommand(string targetName, string text)
        {
            TargetName = targetName ?? throw new ArgumentNullException(nameof(targetName));
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public string TargetName { get; }

        public string Text { get; }
    }
}
