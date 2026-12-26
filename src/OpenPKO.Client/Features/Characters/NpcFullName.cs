using System;

namespace OpenPKO.Client.Features.Characters;

public readonly record struct NpcFullName(string Role, string Name)
{
    private const string RoleSeparator = " - ";

    public static NpcFullName Parse(string fullName)
    {
        var separator = fullName.IndexOf(RoleSeparator, StringComparison.Ordinal);

        return separator < 0
            ? new NpcFullName(string.Empty, fullName)
            : new NpcFullName(fullName[..separator], fullName[(separator + RoleSeparator.Length)..]);
    }
}
