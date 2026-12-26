using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Features.Respawn;

public record ReviveOffer(string Text, RespawnChoice Choice)
{
    // TODO: The server sends a MapTown offer only from a map script check_repatriate_<map>, and the shipped scripts
    // have none. Add the script on the server, then check the MapTown answer live.
    public RespawnChoice Answer(bool isAccepted)
    {
        return (Choice, isAccepted) switch
        {
            (RespawnChoice.InPlace, true) => RespawnChoice.InPlace,
            (RespawnChoice.InPlace, false) => RespawnChoice.InPlaceDeclined,
            (_, true) => RespawnChoice.MapTown,
            (_, false) => RespawnChoice.MapTownDeclined,
        };
    }
}
