using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class MapEnteredEvent : IServerEvent
    {
        public MapEnteredEvent(string mapName, EnterType enterType, CharacterState character, BagSync bag,
            bool isBagLocked, IReadOnlyList<BagItem?> equipment, IReadOnlyList<CharacterState> ships,
            uint mainCharacterId, IReadOnlyDictionary<uint, BagSync>? shipCargo = null)
        {
            MapName = mapName ?? throw new ArgumentNullException(nameof(mapName));
            EnterType = enterType;
            Character = character ?? throw new ArgumentNullException(nameof(character));
            Bag = bag ?? throw new ArgumentNullException(nameof(bag));
            IsBagLocked = isBagLocked;
            Equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            Ships = ships ?? throw new ArgumentNullException(nameof(ships));
            MainCharacterId = mainCharacterId;
            ShipCargo = shipCargo ?? new Dictionary<uint, BagSync>();
            SkillBag = new SkillBagChangedEvent(character.WorldId, SkillBagSyncType.Initial, 0, []);
        }

        public string MapName { get; }

        public EnterType EnterType { get; }

        public CharacterState Character { get; }

        public BagSync Bag { get; }

        public bool IsBagLocked { get; }

        public IReadOnlyList<BagItem?> Equipment { get; }

        public IReadOnlyList<CharacterState> Ships { get; }

        public uint MainCharacterId { get; }

        public IReadOnlyDictionary<uint, BagSync> ShipCargo { get; }

        public SkillBagChangedEvent SkillBag { get; init; }

        public bool CanParty { get; init; }

        public IReadOnlyList<HotbarSlot> HotbarSlots { get; init; } = [];

        public IReadOnlyList<CharacterSkillState> SkillStates { get; init; } = [];

        public IReadOnlyDictionary<uint, IReadOnlyList<CharacterSkillState>> ShipSkillStates { get; init; } =
            new Dictionary<uint, IReadOnlyList<CharacterSkillState>>();
    }
}
