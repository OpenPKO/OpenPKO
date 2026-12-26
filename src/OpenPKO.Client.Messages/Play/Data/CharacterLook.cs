using System;
using System.Collections.Generic;

namespace OpenPKO.Client.Messages.Play.Data
{
    public class CharacterLook
    {
        public CharacterLook(int hairId, IReadOnlyList<int> equipmentIds, Fairy? fairy = null,
            IReadOnlyList<int>? durabilities = null, IReadOnlyList<int>? forgeParameters = null,
            IReadOnlyList<int>? energies = null)
        {
            HairId = hairId;
            EquipmentIds = equipmentIds ?? throw new ArgumentNullException(nameof(equipmentIds));
            Fairy = fairy;
            Durabilities = durabilities;
            ForgeParameters = forgeParameters;
            Energies = energies;
        }

        public int HairId { get; }

        public IReadOnlyList<int> EquipmentIds { get; }

        public Fairy? Fairy { get; }

        public IReadOnlyList<int>? Durabilities { get; }

        public IReadOnlyList<int>? ForgeParameters { get; }

        public IReadOnlyList<int>? Energies { get; }
    }
}
