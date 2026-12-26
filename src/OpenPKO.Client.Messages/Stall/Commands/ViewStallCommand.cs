namespace Top.Client.Messages.Stall.Commands
{
    public record ViewStallCommand(uint SellerId) : IServerCommand;
}
