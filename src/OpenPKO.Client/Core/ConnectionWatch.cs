using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Logging;

namespace OpenPKO.Client.Core;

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
