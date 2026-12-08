using Top.Client.Messages.Events;
using Top.Client.Messages.Stall.Events;
using Top.Client.UI.Localization;
using Top.Logging;

namespace Top.Client.Core;

public class ConnectionWatch(Session session, SceneRouter router, Localizer localizer)
{
    private bool _isOfflineModeStarted;

    public void ReportOfflineMode(OfflineModeStartedEvent started)
    {
        _isOfflineModeStarted = true;
    }

    public void ReportLostConnection(DisconnectedEvent disconnected)
    {
        var isOfflineModeStarted = _isOfflineModeStarted;

        _isOfflineModeStarted = false;

        if (disconnected.Reason == DisconnectReason.ClientClosed || session.CurrentLogin == null)
        {
            return;
        }

        Log.Warning($"the connection to {session.CurrentServer} was lost ({disconnected.Reason})");

        var reason = isOfflineModeStarted
            ? new LocalizedText(Disconnection.OfflineModeKey)
            : Disconnection.GetLocalizedText(disconnected.Reason);

        router.LeaveServer(localizer.Text(reason));
    }
}
