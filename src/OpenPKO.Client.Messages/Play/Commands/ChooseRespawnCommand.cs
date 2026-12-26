using Top.Client.Messages.Play.Data;

namespace Top.Client.Messages.Play.Commands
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
