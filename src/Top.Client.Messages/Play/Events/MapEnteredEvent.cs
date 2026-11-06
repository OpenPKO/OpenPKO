using System;
using System.Collections.Generic;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Messages.Play.Events
{
    public class MapEnteredEvent : IServerEvent
    {
        public MapEnteredEvent(string mapName, EnterType enterType, CharacterState character, BagSync bag,
            bool isBagLocked, IReadOnlyList<BagItem?> equipment, IReadOnlyList<CharacterState> boats,
            uint mainCharacterId, IReadOnlyDictionary<uint, BagSync>? boatCargo = null)
        {
            MapName = mapName ?? throw new ArgumentNullException(nameof(mapName));
            EnterType = enterType;
            Character = character ?? throw new ArgumentNullException(nameof(character));
            Bag = bag ?? throw new ArgumentNullException(nameof(bag));
            IsBagLocked = isBagLocked;
            Equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            Boats = boats ?? throw new ArgumentNullException(nameof(boats));
            MainCharacterId = mainCharacterId;
            BoatCargo = boatCargo ?? new Dictionary<uint, BagSync>();
            SkillBag = new SkillBagChangedEvent(character.WorldId, SkillBagSyncType.Initial, 0, []);
        }

        public string MapName { get; }

        public EnterType EnterType { get; }

        public CharacterState Character { get; }

        public BagSync Bag { get; }

        public bool IsBagLocked { get; }

        public IReadOnlyList<BagItem?> Equipment { get; }

        public IReadOnlyList<CharacterState> Boats { get; }

        public uint MainCharacterId { get; }

        public IReadOnlyDictionary<uint, BagSync> BoatCargo { get; }

        public SkillBagChangedEvent SkillBag { get; init; }

        public IReadOnlyList<HotbarSlot> HotbarSlots { get; init; } = [];
    }
}
