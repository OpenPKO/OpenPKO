using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.Characters;

namespace OpenPKO.Client.Features.Inventory;

public record ItemGemSockets(int OpenCount, IReadOnlyList<InsertedGem?> Gems)
{
    public const int SocketCount = 3;

    private const uint OpenCountDivisor = 1_000_000_000;

    private const uint SocketDigitsBase = 1_000;

    private const uint LevelDigitBase = 10;

    public int ForgeLevel => Gems.Sum(gem => gem?.Level ?? 0);

    public static ItemGemSockets Read(int forgeParameter)
    {
        var value = unchecked((uint)forgeParameter);
        var gems = new InsertedGem?[SocketCount];

        for (var socket = 0; socket < SocketCount; socket++)
        {
            var socketDigits = value / (uint)Math.Pow(SocketDigitsBase, SocketCount - 1 - socket) % SocketDigitsBase;
            var gemId = (int)(socketDigits / LevelDigitBase);

            gems[socket] = gemId != 0 ? new InsertedGem(gemId, (int)(socketDigits % LevelDigitBase)) : null;
        }

        return new ItemGemSockets((int)(value / OpenCountDivisor), gems);
    }
}
