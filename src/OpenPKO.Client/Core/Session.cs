using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Messages.Account.Events;

namespace OpenPKO.Client.Core;

public class Session
{
    public ServerEntry? CurrentServer { get; set; }

    public string? CurrentAccountName { get; set; }

    public LoginSucceededEvent? CurrentLogin { get; set; }
}
