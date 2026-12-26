using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Features.Characters;

public static class CharacterLookExtensions
{
    private const int NoDurability = 0;

    public static int GetItemId(this CharacterLook look, int slot)
    {
        return GetLinkValue(look.EquipmentIds, slot);
    }

    public static int GetForgeParameter(this CharacterLook look, int slot)
    {
        return look.ForgeParameters != null ? GetLinkValue(look.ForgeParameters, slot) : 0;
    }

    public static int GetEnergy(this CharacterLook look, int slot)
    {
        return look.Energies != null ? GetLinkValue(look.Energies, slot) : 0;
    }

    public static bool HasDurability(this CharacterLook look, int slot)
    {
        return look.Durabilities == null || GetLinkValue(look.Durabilities, slot) > NoDurability;
    }

    private static int GetLinkValue(IReadOnlyList<int> values, int slot)
    {
        return slot < values.Count ? values[slot] : 0;
    }
}
