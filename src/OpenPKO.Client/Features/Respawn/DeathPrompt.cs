using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Features.Respawn;

public class DeathPrompt
{
    private static readonly HashSet<string> ArenaMaps =
        new(["teampk", "starena1", "starena2", "starena3"], StringComparer.OrdinalIgnoreCase);

    public bool IsWindowOpen { get; private set; }

    public bool IsOnShip { get; private set; }

    public bool IsTownRespawnSent { get; private set; }

    public ReviveOffer? Offer { get; private set; }

    public void Die(string mapName, bool isOnShip)
    {
        IsOnShip = isOnShip;
        IsWindowOpen = isOnShip || !ArenaMaps.Contains(mapName);
    }

    public void ReceiveOffer(string text, RespawnChoice choice)
    {
        Offer = new ReviveOffer(text, choice);
    }

    public ChooseRespawnCommand? ReturnToTown()
    {
        if (!IsWindowOpen || IsTownRespawnSent)
        {
            return null;
        }

        IsTownRespawnSent = true;
        Offer = null;

        return new ChooseRespawnCommand(RespawnChoice.Town);
    }

    public ChooseRespawnCommand? AnswerOffer(bool isAccepted)
    {
        if (Offer is not { } offer)
        {
            return null;
        }

        Offer = null;

        if (isAccepted)
        {
            IsWindowOpen = false;
        }

        return new ChooseRespawnCommand(offer.Answer(isAccepted));
    }

    public void Respawn()
    {
        IsWindowOpen = false;
        IsTownRespawnSent = false;
        Offer = null;
    }
}
