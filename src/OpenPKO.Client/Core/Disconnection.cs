using System.Collections.Generic;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Core;

public static class Disconnection
{
    public const string TitleKey = "error.connection.title";

    public const string OfflineModeKey = "error.connection.offline-mode";

    public static LocalizedText GetLocalizedText(DisconnectReason reason)
    {
        return reason switch
        {
            DisconnectReason.ClientClosed => new LocalizedText("error.connection.client-closed"),
            DisconnectReason.Unreachable => new LocalizedText("error.connection.unreachable"),
            DisconnectReason.HandshakeFailed => new LocalizedText("error.connection.handshake-failed"),
            DisconnectReason.ServerClosed => new LocalizedText("error.connection.server-closed"),
            DisconnectReason.TimedOut => new LocalizedText("error.connection.timed-out"),
            DisconnectReason.Broken => new LocalizedText("error.connection.broken"),
            _ => new LocalizedText("error.connection.unknown",
                new Dictionary<string, object> { ["reason"] = reason.ToString() })
        };
    }
}
