using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public class ChooseRespawnCommand : IServerCommand
    {
        public ChooseRespawnCommand(RespawnChoice choice)
        {
            Choice = choice;
        }

        public RespawnChoice Choice { get; }
    }
}
