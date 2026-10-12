using Top.Client.Messages.Events;
using Top.Client.UI.Localization;
using Top.Logging;

namespace Top.Client.Core;

public class ConnectionWatch(Session session, SceneRouter router, Localizer localizer)
{
    public void ReportLostConnection(DisconnectedEvent disconnected)
    {
        if (disconnected.Reason == DisconnectReason.ClientClosed || session.CurrentLogin == null)
        {
            return;
        }

        Log.Warning($"the connection to {session.CurrentServer} was lost ({disconnected.Reason})");

        var reason = Disconnection.GetLocalizedText(disconnected.Reason);

        router.LeaveServer(localizer.Text(reason));
    }
}
